namespace Cibdo.Domain.Common;

public interface IFailureFactory<TSelf>
    where TSelf : IFailureFactory<TSelf>
{
    static abstract TSelf CreateFailure(Error error);
}
