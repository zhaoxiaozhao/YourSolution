namespace YourSolution.BuildingBlocks.Domain;

/// <summary>领域事件标记接口，仅表达“领域内发生了某事”，不依赖任何基础设施。</summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredOn { get; }
}
