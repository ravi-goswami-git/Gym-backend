namespace GymManagement.Api.Data.Entities;

/// <summary>Expiry is not a status: a membership has expired when EndDate is in the past.</summary>
public enum MembershipStatus { Active, Frozen, Cancelled }
