namespace FNF.Launcher.Models;

public sealed record ReleaseAssetInfo(string Name, string? BrowserDownloadUrl, string? Sha256Hex, long SizeBytes);

public sealed record SelectedAsset(ReleaseAssetInfo Asset, string DownloadUrl, string? ExpectedSha256);

public sealed record GitHubReleaseInfo(string TagName, string ReleaseName, SelectedAsset SelectedAsset);
