using Xunit;

// The factories create and fill SQL Server databases and share the process
// environment while the host starts, so run these integration tests one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
