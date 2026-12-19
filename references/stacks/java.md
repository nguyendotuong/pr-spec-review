# Stack: Java (Spring Boot, JPA/Hibernate)

Detect: `pom.xml`, `build.gradle` or `build.gradle.kts`. Read together with `../checklists.md`. Use the wrapper (`./mvnw`, `./gradlew`) when the repo has one; on Windows `mvnw.cmd` / `gradlew.bat`.

## Mutation check and test review

CI runs the full suite; the review only compiles the head worktree and runs single tests for the mutation check (SKILL.md Step 6).

| Purpose | Maven | Gradle |
|---|---|---|
| One test (compiles what it needs) | `./mvnw -B -q -pl <module> -am -Dtest='<Class>#<method>' -Dsurefire.failIfNoSpecifiedTests=false test` | `./gradlew :<module>:test --tests '<package>.<Class>.<method>'` |
| Result | `target/surefire-reports/*.xml` | `build/test-results/test/*.xml` |

- Integration tests with Testcontainers need Docker; if Docker is not running, the mutation check is `not_run` with the reason.
- Optional: PIT (`./mvnw org.pitest:pitest-maven:mutationCoverage -DtargetClasses='<class>' -DtargetTests='<test class>'`), only if the repo already uses it.

Coverage bypasses to search in the diff:
- `exclusion`: JaCoCo `<excludes>` in `jacoco-maven-plugin`, Gradle `jacocoTestReport`/`jacocoTestCoverageVerification` `exclude(...)`; a new annotation whose name contains `Generated` (JaCoCo skips it); `lombok.addLombokGeneratedAnnotation = true` in `lombok.config`; `sonar.coverage.exclusions` in `pom.xml` properties, `build.gradle` `sonar { properties { ... } }` or `sonar-project.properties`.
- `suppression`: `// NOSONAR`, `@SuppressWarnings("java:S...")`.
- `skipped_test`: `@Disabled`, JUnit 4 `@Ignore`, `assumeTrue(false)`, surefire `<excludes>` or `<skipTests>`, `-DskipTests` in pipeline YAML, Gradle `test { exclude ... }`, a new `@Tag` that `excludedGroups` filters out.
- `bent_expected`: changed expected values, JSON fixtures or approval files next to a code change.
- `threshold_lowered`: JaCoCo `check` rule `<minimum>` lowered.

Smells common in Java tests:
- `no_assert`: AssertJ `assertThat(actual);` with no matcher asserts nothing.
- `weak_assert`: only `assertNotNull`; `assertThrows(Exception.class, ...)` (any exception passes); JUnit 4 `@Test(expected = Exception.class)`.
- `mock_only`: `when(repo.find(any())).thenReturn(x)` then `assertEquals(x, service.find(id))`; only `verify(repo).save(any())`.
- `mirrors_impl`: expected built with the same mapper (MapStruct) or stream pipeline as the service.
- `flaky`: `LocalDateTime.now()` instead of an injected `Clock`; tests sharing a Spring context that mutate static or database state; H2 for queries that depend on the real database dialect.

## Conventions (`kind: convention`)

- Layers: controller → service → repository; controllers thin; entities never returned from controllers (DTOs/records instead).
- Constructor injection (final fields, Lombok `@RequiredArgsConstructor` if the repo uses it); no field `@Autowired`.
- `@Transactional` on public service methods; `readOnly = true` for queries; not on private methods or self-invoked methods (proxy is bypassed).
- Validation with Bean Validation (`@Valid`, `@NotNull`, …) on request DTOs; rules match BR/docs items.
- Errors through `@ControllerAdvice` / `ProblemDetail`; no stack traces or exception messages in responses.
- Logging with SLF4J placeholders (`log.info("x {}", id)`), no string concatenation, no `System.out`.
- `Optional` only as a return type, never as a field or parameter; records for immutable DTOs where the Java version allows.

## Hidden bugs specific to Java/Spring

- `@Transactional` self-invocation or on a private method: no transaction; checked exceptions do not roll back by default (`rollbackFor`).
- Lazy loading outside a transaction (`LazyInitializationException`) or hidden by `spring.jpa.open-in-view=true` (N+1 in the view layer).
- JPA entity `equals`/`hashCode` based on a generated id or all fields; collections of entities in `HashSet` before persist.
- `@Version` optimistic locking without handling `ObjectOptimisticLockingFailureException`.
- `BigDecimal.equals` (scale-sensitive) instead of `compareTo`; `new BigDecimal(double)`; missing `RoundingMode`.
- `LocalDateTime` for instants (no zone); `ZoneId.systemDefault()` in business logic; Jackson date format changed.
- Boxed `Integer`/`Long` compared with `==` (works only for -128..127).
- Mutable state in singleton beans; `SimpleDateFormat` shared across threads.
- `@Async` / `CompletableFuture` without an executor and without exception handling; `@Scheduled` jobs running on every instance.
- Streams consumed twice; `Collectors.toMap` without merge function on possible duplicates.

## Security specifics

- `SecurityFilterChain`: `authorizeHttpRequests` ends with `anyRequest().authenticated()` or `denyAll()`; new paths are not under a `permitAll()` matcher by accident.
- Method security (`@PreAuthorize`, `@PostAuthorize`) enabled (`@EnableMethodSecurity`) when used; object-level checks for ids from the path.
- `JdbcTemplate`/native queries built by concatenation; JPQL with string concatenation.
- CSRF disabled only for stateless token APIs; CORS not `*` with credentials.
- Actuator endpoints exposed (`management.endpoints.web.exposure.include`) without auth.
- Deserialization of polymorphic types (`@JsonTypeInfo` with class names) from user input.

## Performance (code reading)

- N+1 from lazy associations; missing `JOIN FETCH` / `@EntityGraph`; `@BatchSize` where appropriate.
- Fetch join on a collection with pagination: Hibernate logs "firstResult/maxResults specified with collection fetch; applying in memory" and loads every row.
- Loading entities to count or check existence (`existsBy…`, `count…` instead).
- Connection pool (HikariCP) size vs. new parallel work; long transactions around remote calls.
- `@Cacheable` key missing tenant/user; cache never evicted (`@CacheEvict`).

## Design patterns usually found in Spring repos

| Pattern | Typical place | Good sign | Warning sign |
|---|---|---|---|
| Layered service | `*Service`, `*Repository` | Service owns the transaction and the rule | Rule duplicated in controller and service |
| Spring Data repository | `JpaRepository` | Derived queries or explicit `@Query` | Business logic in default methods |
| DTO mapping | MapStruct / records | Explicit mapping, tested | Entities serialized directly |
| Events | `ApplicationEventPublisher`, `@TransactionalEventListener` | Listener after commit | Side effects before commit |
| Strategy | `Map<String, Handler>` injected | New case = new bean | `switch` growing per ticket |

## Benchmark tools

| Level | Tool |
|---|---|
| Micro | JMH in a throwaway module in `<tmp>` depending on the built jar of base and of head (`./mvnw -B -DskipTests package` in each worktree). Run with `-prof gc` to get `gc.alloc.rate.norm` (bytes/op). Report score (ops/s or avgt) with error; set `noise_pct` from error/score. |
| DB | SQL from Hibernate logging (`spring.jpa.show-sql`, parameters off in shared logs); plan per `../benchmarking.md`. |
| API | Run the app from each worktree (`java -jar target/<app>.jar --server.port=5099` with a local profile); during the load record GC with `jstat -gcutil <pid> 1000` or JFR (`jcmd <pid> JFR.start duration=60s filename=<evidence>/head.jfr`): GC pause total, young/old collections, allocation rate, heap after GC. |
