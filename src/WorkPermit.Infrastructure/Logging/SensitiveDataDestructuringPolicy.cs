using System.Reflection;
using Serilog.Core;
using Serilog.Events;
using WorkPermit.Domain.Security;

namespace WorkPermit.Infrastructure.Logging;

public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, out LogEventPropertyValue result)
    {
        var type = value.GetType();
        if (type.IsPrimitive || value is string or Guid or DateTime or DateTimeOffset or decimal)
        {
            result = null!;
            return false;
        }

        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToArray();

        var hasSensitive = properties.Any(IsSensitiveProperty);
        if (!hasSensitive)
        {
            result = null!;
            return false;
        }

        var logProperties = new List<LogEventProperty>(properties.Length);
        foreach (var property in properties)
        {
            if (IsSensitiveProperty(property))
            {
                logProperties.Add(new LogEventProperty(property.Name, new ScalarValue("[REDACTED]")));
            }
            else
            {
                var propValue = property.GetValue(value);
                logProperties.Add(new LogEventProperty(property.Name, propertyValueFactory.CreatePropertyValue(propValue, destructureObjects: true)));
            }
        }

        result = new StructureValue(logProperties, type.Name);
        return true;
    }

    private static bool IsSensitiveProperty(PropertyInfo property)
    {
        return property.GetCustomAttribute<SensitiveAttribute>() is not null ||
               WorkPermitJsonFormatter.IsSensitivePropertyName(property.Name);
    }
}
