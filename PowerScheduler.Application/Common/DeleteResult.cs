namespace PowerScheduler.Application.Common;

public enum DeleteResult
{
    Deleted = 0,
    NotFound = 1,
    HasDependents = 2
}
