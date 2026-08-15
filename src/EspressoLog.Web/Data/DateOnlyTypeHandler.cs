using System.Data;
using System.Globalization;
using Dapper;

namespace EspressoLog.Web.Data;

/// <summary>
/// Dapper kennt <see cref="DateOnly"/> nicht von Haus aus; Npgsql schreibt und liest den Typ
/// dagegen nativ als <c>date</c>. Dieser Handler schließt die Lücke.
/// Deckt auch <c>DateOnly?</c> ab – Dapper löst Nullable vor dem Lookup auf.
/// </summary>
public sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.DbType = DbType.Date;
        parameter.Value = value;
    }

    public override DateOnly Parse(object value) => value switch
    {
        DateOnly date => date,
        DateTime dateTime => DateOnly.FromDateTime(dateTime),
        string text => DateOnly.Parse(text, CultureInfo.InvariantCulture),
        _ => throw new InvalidCastException($"{value?.GetType().Name ?? "null"} lässt sich nicht in DateOnly umwandeln.")
    };
}
