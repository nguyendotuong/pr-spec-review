namespace PrReport.Tests;

public class ReportValidatorTests
{
    private static List<ValidationIssue> Errors(Report report, IReadOnlyCollection<string>? ticketItems = null, Report? previous = null) =>
        ReportValidator.Validate(report, ticketItems, previous).Where(i => i.Level == IssueLevel.Error).ToList();

    private static void AssertError(Report report, string expectedText, IReadOnlyCollection<string>? ticketItems = null, Report? previous = null) =>
        Assert.Contains(Errors(report, ticketItems, previous), i => i.ToString().Contains(expectedText, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void Valid_high_risk_report_has_no_errors() => Assert.Empty(Errors(TestReports.ValidHighRisk()));

    [Fact]
    public void Spec_item_without_traceability_row_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { SpecItems = ["AC-1", "AC-2", "AC-3"] }, "AC-3 has no traceability row");

    [Fact]
    public void Ticket_item_without_traceability_row_is_an_error() =>
        AssertError(TestReports.ValidHighRisk(), "AC-3 appears in the ticket file", ["AC-1", "AC-2", "AC-3"]);

    [Fact]
    public void Empty_spec_items_is_an_error_unless_blocked()
    {
        AssertError(TestReports.ValidHighRisk() with { SpecItems = [] }, "spec_items");
        var blocked = TestReports.ValidHighRisk() with { SpecItems = [], Verdict = "blocked", Ticket = null, ApprovalNote = null };
        Assert.DoesNotContain(Errors(blocked), i => i.Path == "spec_items");
    }

    [Fact]
    public void Done_item_without_test_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { Traceability = [TestReports.Trace("AC-1") with { Test = "—" }, TestReports.Trace("AC-2")] },
            "AC-1 is done but cites no test");

    [Fact]
    public void Done_item_whose_test_survived_the_mutation_check_is_an_error()
    {
        var report = TestReports.ValidHighRisk();
        report = report with { TestQuality = report.TestQuality! with { MutationChecks = [new MutationCheck { Item = "AC-2", Result = "survived" }] } };
        AssertError(report, "AC-2 is done but its test survived");
    }

    [Theory]
    [InlineData("weak")]
    [InlineData("useless")]
    public void Done_item_without_a_proving_test_is_an_error(string verdict)
    {
        var report = WithTests(TestReports.Proves("A", "AC-1"),
            new TestReview { Name = "B", Items = ["AC-2"], Verdict = verdict, Smells = ["weak_assert"], Finding = "F-1" });
        report = report with { Verdict = "changes", ApprovalNote = null, Findings = [new Finding { Id = "F-1", Severity = "major", Confidence = 90, Comment = "c" }] };
        AssertError(report, "AC-2 is done but no reviewed test with verdict proves covers it");
    }

    [Fact]
    public void Proving_test_with_a_disqualifying_smell_is_an_error() =>
        AssertError(WithTests(TestReports.Proves("A", "AC-1") with { Smells = ["mirrors_impl"] }, TestReports.Proves("B", "AC-2")),
            "A is marked proves but has mirrors_impl");

    [Fact]
    public void Proving_test_may_have_a_minor_smell() =>
        Assert.Empty(Errors(WithTests(TestReports.Proves("A", "AC-1") with { Smells = ["happy_path_only"] }, TestReports.Proves("B", "AC-2"))));

    [Fact]
    public void Weak_test_must_name_its_smells() =>
        AssertError(WithTests(TestReports.Proves("A", "AC-1"), TestReports.Proves("B", "AC-2"), new TestReview { Name = "C", Verdict = "weak" }),
            "C is weak: list the smells");

    [Fact]
    public void Useless_test_claiming_an_item_needs_a_blocker_or_major_finding()
    {
        var useless = new TestReview { Name = "C", Items = ["AC-1"], Verdict = "useless", Smells = ["no_assert"] };
        var report = WithTests(TestReports.Proves("A", "AC-1"), TestReports.Proves("B", "AC-2"), useless);
        AssertError(report, "C claims to prove AC-1 but proves nothing: link a blocker or major finding");

        var minor = report with
        {
            TestQuality = report.TestQuality! with { Tests = [.. report.TestQuality.Tests.Take(2), useless with { Finding = "F-1" }] },
            Findings = [new Finding { Id = "F-1", Severity = "minor" }],
        };
        AssertError(minor, "finding F-1 must be blocker or major, not minor");
    }

    [Fact]
    public void Useless_test_for_no_item_is_only_a_warning()
    {
        var report = WithTests(TestReports.Proves("A", "AC-1"), TestReports.Proves("B", "AC-2"),
            new TestReview { Name = "Dto", Verdict = "useless", Smells = ["trivial"] });
        Assert.Empty(Errors(report));
        Assert.Contains(ReportValidator.Validate(report), i => i.Level == IssueLevel.Warning && i.Message.Contains("only adds coverage"));
    }

    [Fact]
    public void Unjustified_coverage_bypass_needs_a_serious_finding() =>
        AssertError(WithBypass(new CoverageBypass { Kind = "exclusion", Location = "sonar-project.properties:4" }),
            "unjustified exclusion at sonar-project.properties:4: link a blocker or major finding");

    [Fact]
    public void Justified_coverage_bypass_needs_the_reason() =>
        AssertError(WithBypass(new CoverageBypass { Kind = "skipped_test", Justified = true }), "needs the reason in note");

    [Fact]
    public void Justified_coverage_bypass_with_a_reason_is_accepted() =>
        Assert.Empty(Errors(WithBypass(new CoverageBypass { Kind = "skipped_test", Justified = true, Note = "Replaced by B." })));

    [Fact]
    public void High_risk_without_a_mutation_check_is_an_error()
    {
        var report = TestReports.ValidHighRisk();
        AssertError(report with { TestQuality = report.TestQuality! with { MutationChecks = [] } }, "run the mutation check");
        Assert.DoesNotContain(Errors(report with { Risk = "medium", TestQuality = report.TestQuality! with { MutationChecks = [] } }),
            i => i.Path == "test_quality.mutation_checks");
    }

    [Fact]
    public void Unknown_smell_is_an_error() =>
        AssertError(WithTests(TestReports.Proves("A", "AC-1") with { Smells = ["looks_odd"] }, TestReports.Proves("B", "AC-2")),
            "test_quality.tests[0].smells[0]");

    [Theory]
    [InlineData("security")]
    [InlineData("breaking")]
    [InlineData("hidden_bugs")]
    [InlineData("tests")]
    public void High_risk_without_a_required_checklist_is_an_error(string kind)
    {
        var report = TestReports.ValidHighRisk();
        AssertError(report with { Checklists = report.Checklists.Where(c => c.Kind != kind).ToList() }, $"'{kind}' checklist");
    }

    [Fact]
    public void Low_risk_needs_no_checklist() =>
        Assert.Empty(Errors(TestReports.ValidHighRisk() with { Risk = "low", Checklists = [], Deploy = null, HumanMustCheck = [] }));

    [Fact]
    public void High_risk_without_rollback_plan_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { Deploy = new Deploy() }, "rollback plan");

    [Fact]
    public void High_risk_with_one_place_to_read_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { HumanMustCheck = ["one"] }, "2-4 places");

    [Fact]
    public void Medium_risk_without_test_quality_review_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { Risk = "medium", TestQuality = null }, "unit test quality review");

    [Theory]
    [InlineData("ci")]
    [InlineData("sonar")]
    public void Pipeline_status_must_be_read(string gate)
    {
        var tq = TestReports.ValidHighRisk().TestQuality!;
        tq = gate == "ci" ? tq with { Ci = null } : tq with { Sonar = null };
        AssertError(TestReports.ValidHighRisk() with { TestQuality = tq }, $"test_quality.{gate}");
    }

    [Fact]
    public void Ready_verdict_with_a_blocker_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with
        {
            Findings = [new Finding { Id = "F-1", Severity = "blocker", Confidence = 95, Comment = "c" }],
        }, "cannot be ready");

    [Fact]
    public void Ready_verdict_with_a_failed_pipeline_is_an_error()
    {
        var report = TestReports.ValidHighRisk();
        AssertError(report with { TestQuality = report.TestQuality! with { Sonar = new SonarStatus { Gate = "failed" } } }, "Sonar quality gate failed");
        AssertError(report with { TestQuality = report.TestQuality! with { Ci = new CiStatus { Status = "failed" } } }, "CI failed");
    }

    [Fact]
    public void Ready_verdict_with_a_contradicted_item_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { Traceability = [TestReports.Trace("AC-1"), TestReports.Trace("AC-2", "contradicts")] },
            "AC/BR missing or contradicting: AC-2");

    [Fact]
    public void No_ticket_requires_a_blocked_verdict() =>
        AssertError(TestReports.ValidHighRisk() with { Ticket = null }, "must be blocked");

    [Fact]
    public void Approval_note_is_only_for_ready()
    {
        AssertError(TestReports.ValidHighRisk() with { ApprovalNote = null }, "needs the draft approval note");
        AssertError(TestReports.ValidHighRisk() with
        {
            Verdict = "changes",
            Findings = [new Finding { Id = "F-1", Severity = "major", Confidence = 90, Comment = "c" }],
        }, "only when the verdict is ready");
    }

    [Fact]
    public void Own_finding_below_80_confidence_is_an_error_but_plugin_finding_is_not()
    {
        var own = new Finding { Id = "F-1", Severity = "minor", Confidence = 60, Source = "pr-spec-review" };
        AssertError(TestReports.ValidHighRisk() with { Findings = [own] }, "move it to human_must_check");

        var plugin = own with { Source = "code-review" };
        Assert.Empty(Errors(TestReports.ValidHighRisk() with { Findings = [plugin] }));
    }

    [Fact]
    public void Duplicate_finding_ids_are_an_error() =>
        AssertError(TestReports.ValidHighRisk() with
        {
            Findings = [new Finding { Id = "F-1", Severity = "minor" }, new Finding { Id = "F-1", Severity = "minor" }],
        }, "F-1 appears 2 times");

    [Fact]
    public void Measured_benchmark_without_evidence_is_an_error() =>
        AssertError(WithMetric("api", new Metric { Name = "p95", Base = "41 ms", Head = "42 ms", Delta = "+2%", Verdict = "same" }, evidence: []),
            "raw output files");

    [Theory]
    [InlineData("api", "+17%", "same", "beyond the ±10% noise threshold")]
    [InlineData("api", "+4%", "worse", "inside the ±10% noise threshold")]
    [InlineData("bundle", "+3%", "same", "beyond the ±1% noise threshold")]
    public void Metric_verdict_must_match_the_noise_threshold(string level, string delta, string verdict, string expected) =>
        AssertError(WithMetric(level, new Metric { Name = "p50", Base = "18 ms", Head = "21 ms", Delta = delta, Verdict = verdict }), expected);

    [Theory]
    [InlineData("api", "+76%", "worse")]
    [InlineData("api", "−4%", "same")]
    [InlineData("micro", "+40%", "same")]
    public void Metric_verdict_inside_the_rule_is_accepted(string level, string delta, string verdict) =>
        Assert.Empty(Errors(WithMetric(level, new Metric { Name = "p95", Base = "41 ms", Head = "72 ms", Delta = delta, Verdict = verdict })));

    [Fact]
    public void Metric_without_base_cannot_have_a_verdict() =>
        AssertError(WithMetric("micro", new Metric { Name = "Allocated / op", Base = "—", Head = "1.2 KB", Delta = "new", Verdict = "worse" }),
            "has no base value");

    [Fact]
    public void Re_review_lists_must_match_the_findings()
    {
        var finding = new Finding { Id = "F-2", Severity = "minor" };
        var report = TestReports.ValidHighRisk() with { Findings = [finding] };

        AssertError(report with { ReReview = new ReReview { PreviousSha = "abc", Resolved = ["F-2"] } }, "listed as resolved but is still in findings");
        AssertError(report with { ReReview = new ReReview { PreviousSha = "abc", StillOpen = ["F-9"], New = ["F-2"] } }, "F-9 is listed as still open or new");
        AssertError(report with { ReReview = new ReReview { PreviousSha = "abc" } }, "F-2 must be listed");
        Assert.Empty(Errors(report with { ReReview = new ReReview { PreviousSha = "abc", Resolved = ["F-1"], New = ["F-2"] } }));
    }

    [Fact]
    public void Unknown_status_value_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { Traceability = [TestReports.Trace("AC-1", "ok"), TestReports.Trace("AC-2")] },
            "traceability[0].status");

    [Theory]
    [InlineData(null, "required")]
    [InlineData("yesterday", "is not a date")]
    public void Generated_at_must_be_a_date(string? value, string expected) =>
        AssertError(TestReports.ValidHighRisk() with { GeneratedAt = value }, expected);

    [Fact]
    public void Misspelt_finding_source_is_an_error() =>
        AssertError(TestReports.ValidHighRisk() with { Findings = [new Finding { Id = "F-1", Severity = "minor", Confidence = 60, Source = "self" }] },
            "findings[0].source");

    [Fact]
    public void Low_risk_done_item_needs_no_test()
    {
        var report = TestReports.ValidHighRisk() with
        {
            Risk = "low", TestQuality = null, Checklists = [], Deploy = null, HumanMustCheck = [],
            Traceability = [TestReports.Trace("AC-1") with { Test = "—", Note = "Text checked on the page" }, TestReports.Trace("AC-2") with { Test = "—" }],
        };
        Assert.Empty(Errors(report));
        Assert.Contains(ReportValidator.Validate(report), i => i.Level == IssueLevel.Warning && i.Message.Contains("AC-2 is done without a test"));
    }

    [Fact]
    public void Reviewing_fewer_tests_than_the_diff_changes_is_a_warning()
    {
        var report = TestReports.ValidHighRisk();
        report = report with { TestQuality = report.TestQuality! with { Diff = new TestDiff { Added = 3, Modified = 1 } } };
        Assert.Contains(ReportValidator.Validate(report), i => i.Level == IssueLevel.Warning && i.Message.Contains("2 test(s) reviewed, but the diff adds or modifies 4"));
    }

    [Fact]
    public void Skipped_test_listed_as_a_bypass_counts_as_reviewed()
    {
        var report = TestReports.ValidHighRisk();
        report = report with
        {
            TestQuality = report.TestQuality! with
            {
                Diff = new TestDiff { Added = 2, Modified = 1, Skipped = 1 },
                Bypasses = [new CoverageBypass { Kind = "skipped_test", Justified = true, Note = "Replaced" }],
            },
        };
        Assert.DoesNotContain(ReportValidator.Validate(report), i => i.Message.Contains("test(s) reviewed"));
    }

    [Theory]
    [InlineData(6, 1, 1, "6 floors")]
    [InlineData(1, 4, 1, "4 gates")]
    [InlineData(1, 1, 5, "5 rooms")]
    public void Analogy_that_does_not_fit_the_drawing_is_an_error(int floors, int gates, int rooms, string expected)
    {
        var floor = new Floor
        {
            Label = "Floor",
            Gates = Enumerable.Range(0, gates).Select(i => new Gate { Label = $"G{i}", State = "new" }).ToList(),
            Rooms = Enumerable.Range(0, rooms).Select(i => $"R{i}").ToList(),
        };
        var analogy = new Analogy { After = new Building { Floors = Enumerable.Repeat(floor, floors).ToList() } };
        AssertError(TestReports.ValidHighRisk() with { Flow = new Flow { Analogy = analogy } }, expected);
    }

    [Theory]
    [InlineData("graph TD\n A-->B", null, "must start with 'sequenceDiagram'")]
    [InlineData("sequenceDiagram\n participant Người as User", null, "participant id 'Người'")]
    [InlineData(null, "classDiagram\n class Result<T>", "write generics as Name~T~")]
    [InlineData("%% to be drawn", null, "must start with 'sequenceDiagram'")]
    public void Broken_mermaid_is_an_error(string? sequence, string? classDiagram, string expected) =>
        AssertError(TestReports.ValidHighRisk() with
        {
            Flow = new Flow { Sequence = sequence, ClassDiagram = classDiagram },
        }, expected);

    [Fact]
    public void Valid_mermaid_is_accepted() =>
        Assert.Empty(Errors(TestReports.ValidHighRisk() with
        {
            Flow = new Flow
            {
                Sequence = "sequenceDiagram\n  participant AuthZ as PermissionAuthorizationHandler\n  AuthZ->>Svc: GetAsync()",
                ClassDiagram = "classDiagram\n  class IService{<<interface>>\n  +Get()}\n  IService <|.. Service\n  class Result~T~",
            },
        }));

    [Fact]
    public void Previous_report_holds_finding_ids_stable()
    {
        var previous = TestReports.ValidHighRisk() with
        {
            Pr = TestReports.ValidHighRisk().Pr with { HeadSha = "4c3b2a1d0e" },
            Findings = [new Finding { Id = "F-1", Severity = "major" }, new Finding { Id = "F-2", Severity = "minor" }],
        };
        var report = TestReports.ValidHighRisk() with
        {
            Verdict = "changes", ApprovalNote = null,
            Findings = [new Finding { Id = "F-2", Severity = "minor" }, new Finding { Id = "F-3", Severity = "minor" }],
            ReReview = new ReReview { PreviousSha = "4c3b2a1", Resolved = ["F-1"], StillOpen = ["F-2"], New = ["F-3"] },
        };
        Assert.Empty(Errors(report, previous: previous));

        AssertError(report with { ReReview = report.ReReview with { Resolved = [] } }, "F-1 from the previous review is neither resolved nor still open", previous: previous);
        AssertError(report with
        {
            Findings = [new Finding { Id = "F-2", Severity = "minor" }, new Finding { Id = "F-1", Severity = "minor" }],
            ReReview = report.ReReview with { Resolved = [], New = ["F-1"] },
        }, "F-1 was already used in the previous review", previous: previous);
        AssertError(report with { ReReview = report.ReReview with { PreviousSha = "aaaaaaa" } }, "does not match the previous report's head", previous: previous);
    }

    [Fact]
    public void Id_resolved_in_the_previous_review_is_not_reused()
    {
        var previous = TestReports.ValidHighRisk() with
        {
            Pr = TestReports.ValidHighRisk().Pr with { HeadSha = "4c3b2a1d0e" },
            Findings = [new Finding { Id = "F-2", Severity = "minor" }],
            ReReview = new ReReview { PreviousSha = "1a2b3c4", Resolved = ["F-1"], StillOpen = ["F-2"] },
        };
        var report = TestReports.ValidHighRisk() with
        {
            Verdict = "changes", ApprovalNote = null,
            Findings = [new Finding { Id = "F-2", Severity = "minor" }, new Finding { Id = "F-1", Severity = "minor" }],
            ReReview = new ReReview { PreviousSha = "4c3b2a1", StillOpen = ["F-2"], New = ["F-1"] },
        };
        AssertError(report, "F-1 was already used in the previous review", previous: previous);
    }

    [Fact]
    public void Missing_previous_report_is_a_warning() =>
        Assert.Contains(ReportValidator.Validate(TestReports.ValidHighRisk() with { ReReview = new ReReview { PreviousSha = "abc" } }),
            i => i.Level == IssueLevel.Warning && i.Path == "re_review");

    [Fact]
    public void Ticket_comments_are_not_scanned_when_the_ticket_has_criteria_sections()
    {
        const string ticket = """
            # PROJ-210 RBAC
            Background mentions BR-9 of another ticket.
            ## Acceptance criteria
            - AC-1: 403 without permission
            ### Edge cases
            - AC-2: multi-tenant user
            ## Business rules
            - BR-1: Admin has every permission
            ## Comments
            - PO: drop AC-99, see BR-5 in PROJ-300
            """;
        Assert.Equal(new[] { "AC-1", "AC-2", "BR-1" }, ReportValidator.ExtractTicketItems(ticket));
    }

    [Fact]
    public void Criteria_written_as_sub_headings_are_found()
    {
        const string ticket = """
            ## Acceptance criteria
            ### AC-1: 403 without permission
            The endpoint answers 403.
            ### AC-2: Admin sees everything
            ## Comments
            - see AC-9
            """;
        Assert.Equal(new[] { "AC-1", "AC-2" }, ReportValidator.ExtractTicketItems(ticket));
    }

    [Fact]
    public void Ticket_items_are_extracted_once_each() =>
        Assert.Equal(new[] { "AC-1", "BR-2", "AC-3" }, ReportValidator.ExtractTicketItems("AC-1 then BR-2, AC-1 again, AC-3. XAC-9 is not one"));

    [Theory]
    [InlineData("+76%", 76.0)]
    [InlineData("−19%", -19.0)]
    [InlineData("-2,5 %", -2.5)]
    [InlineData("+2.7 pt", null)]
    [InlineData("new", null)]
    public void Percent_deltas_are_parsed(string text, double? expected) => Assert.Equal(expected, ReportValidator.ParsePercent(text));

    private static Report WithTests(params TestReview[] tests)
    {
        var report = TestReports.ValidHighRisk();
        return report with { TestQuality = report.TestQuality! with { Tests = [.. tests] } };
    }

    private static Report WithBypass(CoverageBypass bypass)
    {
        var report = TestReports.ValidHighRisk();
        return report with { TestQuality = report.TestQuality! with { Bypasses = [bypass] } };
    }

    private static Report WithMetric(string level, Metric metric, List<string>? evidence = null) =>
        TestReports.ValidHighRisk() with
        {
            Performance = new Performance
            {
                Benchmarks = [new Benchmark { Scenario = "s", Level = level, Measured = true, Runs = 3, Evidence = evidence ?? ["evidence/raw.json"], Metrics = [metric] }],
            },
        };
}
