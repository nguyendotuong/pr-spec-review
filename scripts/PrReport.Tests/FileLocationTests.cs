namespace PrReport.Tests;

public class FileLocationTests
{
    [Theory]
    [InlineData("src/Api/X.cs:12-20", "src/Api/X.cs", 12, 20)]
    [InlineData("sonar-project.properties:12", "sonar-project.properties", 12, null)]
    [InlineData("docker/Dockerfile:12", "docker/Dockerfile", 12, null)]
    [InlineData("src/app/(admin)/orders/[id]/page.tsx:42", "src/app/(admin)/orders/[id]/page.tsx", 42, null)]
    [InlineData("packages/@scope/ui/index.ts", "packages/@scope/ui/index.ts", null, null)]
    [InlineData(".github/workflows/ci.yml:41", ".github/workflows/ci.yml", 41, null)]
    public void File_references_are_recognised(string text, string path, int? line, int? end) =>
        Assert.Equal(new FileLocation(path, line, end), FileLocation.Parse(text));

    [Theory]
    [InlineData("Orders.Approve")]
    [InlineData("async/await")]
    [InlineData("src/Api")]
    [InlineData("PermissionService.cs")]
    [InlineData("TimeoutSeconds:30")]
    [InlineData("../secrets/key.pem:1")]
    [InlineData("/api/shipments/export")]
    [InlineData("User.FindFirst(\"tenant_id\")")]
    [InlineData("Result<T>")]
    public void Identifiers_and_routes_are_not_files(string text) => Assert.Null(FileLocation.Parse(text));
}
