using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Qhatu.Api.Infrastructure.Data;

/// <summary>
/// Interceptor de transacciones EF Core que inyecta el contexto RLS (`app.current_university_id`)
/// y el límite `SET LOCAL statement_timeout = '5s'` compatible con PgBouncer/Supavisor Transaction Mode.
/// </summary>
public sealed class TenantDbTransactionInterceptor(ITenantContext tenantContext) : DbTransactionInterceptor
{
    /// <inheritdoc />
    public override DbTransaction TransactionStarted(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result)
    {
        using var cmd = ConfigureCommand(connection, result);
        cmd.ExecuteNonQuery();
        return result;
    }

    /// <inheritdoc />
    public override async ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        await using var cmd = ConfigureCommand(connection, result);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return result;
    }

    private DbCommand ConfigureCommand(DbConnection connection, DbTransaction transaction)
    {
        var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;

        if (tenantContext.UniversityId is { } universityId)
        {
            cmd.CommandText = "SET LOCAL statement_timeout = '5s'; SELECT set_config('app.current_university_id', @university_id, true);";
            var param = cmd.CreateParameter();
            param.ParameterName = "university_id";
            param.DbType = DbType.String;
            param.Value = universityId.ToString();
            cmd.Parameters.Add(param);
        }
        else
        {
            cmd.CommandText = "SET LOCAL statement_timeout = '5s';";
        }

        return cmd;
    }
}
