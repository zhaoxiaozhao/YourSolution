namespace YourSolution.BuildingBlocks.Domain;

/// <summary>违反领域不变式时抛出，代表业务规则冲突而非技术故障。</summary>
public sealed class DomainException(string message) : Exception(message);
