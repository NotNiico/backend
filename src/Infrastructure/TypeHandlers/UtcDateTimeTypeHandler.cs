namespace Infrastructure.TypeHandlers;

using System.Data;
using Dapper;

public class UtcDateTimeTypeHandler : SqlMapper.TypeHandler<DateTime>
{
    public override void SetValue(IDbDataParameter parameter, DateTime value)
    {
        parameter.Value = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
    }

    public override DateTime Parse(object value)
    {
        return DateTime.SpecifyKind((DateTime)value, DateTimeKind.Utc);
    }
}
