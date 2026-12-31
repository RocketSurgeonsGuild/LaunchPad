using System.Data;
using System.Data.Common;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     What a database says to the statement that is tried before a commit. None that the other tests run on refuses it for another reason than the
///     transaction, but Oracle had no SELECT without a FROM for long, and any can take too long.
/// </summary>
public class AbortedTransactionTests
{
    [Test]
    [Arguments("", false)]
    [Arguments("25P02", true)]
    [Arguments("42000,42000", false)]
    [Arguments("none,none", false)]
    // The statement failed by itself, and took the transaction with it.
    [Arguments("57014,25P02", true)]
    [Arguments("none", false)]
    public async Task Should_Say_That_Nothing_Is_Committed_Only_When_The_Database_Does(string answers, bool isAborted)
    {
        await ( AbortedTransaction.Before(Transaction()) is { } ).Should().BeEqualTo(isAborted);
        await ( await AbortedTransaction.BeforeAsync(Transaction(), CancellationToken.None) is { } ).Should().BeEqualTo(isAborted);

        FakeTransaction Transaction() => new(new(new(answers.Split(',', StringSplitOptions.RemoveEmptyEntries))));
    }

    // An execution strategy tries the whole work again for what the driver says of a lost connection, and not for what it says of a closed one.
    [Test]
    public async Task Should_Let_The_Loss_Of_The_Connection_Through()
    {
        await Assert.That(() => AbortedTransaction.Before(Transaction())).Throws<FakeException>();
        await Assert.That(async () => await AbortedTransaction.BeforeAsync(Transaction(), CancellationToken.None)).Throws<FakeException>();

        static FakeTransaction Transaction() => new(new(new(["lost"])));
    }

    // Whoever cancels it has to hear that the commit was not made.
    [Test]
    public async Task Should_Not_Go_On_With_A_Commit_That_Is_Cancelled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.That(async () => await AbortedTransaction.BeforeAsync(new FakeTransaction(new(new(["none"]))), cancelled.Token)).Throws<OperationCanceledException>();
    }

    private sealed class FakeException(string? state) : DbException("no")
    {
        public override string? SqlState => state;
    }

    private sealed class FakeTransaction(FakeConnection connection) : DbTransaction
    {
        public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;
        protected override DbConnection DbConnection => connection;
        public override void Commit() => throw new NotSupportedException();
        public override void Rollback() => throw new NotSupportedException();
    }

    /// <summary>Fails with one state after another, and succeeds after them.</summary>
    private sealed class FakeConnection(Queue<string> answers) : DbConnection
    {
        private ConnectionState _state = ConnectionState.Open;

        [AllowNull]
        public override string ConnectionString { get; set; } = "";
        public override string Database => "";
        public override string DataSource => "";
        public override string ServerVersion => "";
        public override ConnectionState State => _state;
        public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();
        protected override DbCommand CreateDbCommand() => new FakeCommand(this, answers);
    }

    private sealed class FakeCommand(FakeConnection connection, Queue<string> answers) : DbCommand
    {
        [AllowNull]
        public override string CommandText { get; set; } = "";
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; }
        protected override DbParameterCollection DbParameterCollection => throw new NotSupportedException();
        protected override DbTransaction? DbTransaction { get; set; }
        public override void Cancel() { }
        public override int ExecuteNonQuery() => throw new NotSupportedException();

        public override object ExecuteScalar()
        {
            if (connection.State != ConnectionState.Open) throw new InvalidOperationException("Connection is not open");
            if (!answers.TryDequeue(out var state)) return 1;
            if (state == "lost") connection.Close();
            throw new FakeException(state is "none" or "lost" ? null : state);
        }

        public override void Prepare() { }
        protected override DbParameter CreateDbParameter() => throw new NotSupportedException();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new NotSupportedException();
    }
}
