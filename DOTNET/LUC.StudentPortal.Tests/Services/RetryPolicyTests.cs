using LUC.StudentPortal.Services;

namespace LUC.StudentPortal.Tests.Services;

public class RetryPolicyTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 5)]
    [InlineData(3, 15)]
    [InlineData(4, 60)]
    [InlineData(5, 240)]
    [InlineData(6, 240)]   // the last delay repeats
    [InlineData(50, 240)]
    [InlineData(0, 1)]     // defensive: never a negative index
    public void DelayAfter_FollowsTheBackoffSchedule(int attemptsMade, int expectedMinutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), RetryPolicy.DelayAfter(attemptsMade));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(5, false)]
    [InlineData(6, true)]
    [InlineData(7, true)]
    public void IsExhausted_IsTrueOnceTheAttemptLimitIsReached(int attemptsMade, bool expected)
    {
        Assert.Equal(expected, RetryPolicy.IsExhausted(attemptsMade));
    }

    [Fact]
    public void MaxAttempts_IsSix()
    {
        // If this changes on purpose, update the design notes and the admin guidance too.
        Assert.Equal(6, RetryPolicy.MaxAttempts);
    }
}