namespace Cibdo.Api.Endpoints.Admin;

public sealed record ReverseTransferRequest(string Reason, bool CoverShortfall = false);
