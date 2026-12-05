namespace BggIntegration.Application.DTOs;

public sealed record SyncStatusDto(
	MembershipSyncStatusDto MembershipSync,
	RefreshStatusDto Refresh,
	IReadOnlyList<SyncErrorDto> RecentErrors,
	int ErrorCount);