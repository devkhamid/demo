using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace TableOfRecords;

public static class TableOfRecordsCreator
{
    public static void WriteTable<T>(ICollection<T>? collection, TextWriter? writer)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(writer);

        if (collection.Count == 0)
        {
            throw new ArgumentException("Collection is empty", nameof(collection));
        }

        var type = typeof(T);
        var props = type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead)
            .OrderBy(p => p.MetadataToken)
            .ToArray();

        var culture = CultureInfo.InvariantCulture;

        var widths = new int[props.Length];
        for (int i = 0; i < props.Length; i++)
        {
            widths[i] = props[i].Name.Length;
        }

        foreach (var item in collection)
        {
            for (int i = 0; i < props.Length; i++)
            {
                var p = props[i];
                var val = p.GetValue(item);

                string s = val switch
                {
                    null => string.Empty,
                    IFormattable f when val is not string and not char
                        => f.ToString(null, culture) ?? string.Empty,
                    _ => val.ToString() ?? string.Empty
                };

                if (s.Length > widths[i])
                {
                    widths[i] = s.Length;
                }
            }
        }

        string MakeSeparator()
        {
            var sb = new StringBuilder();
            sb.Append('+');

            foreach (var w in widths)
            {
                sb.Append(new string('-', w + 2));
                sb.Append('+');
            }

            return sb.ToString();
        }

        bool IsRightAligned(PropertyInfo p)
        {
            var tc = Type.GetTypeCode(p.PropertyType);

            return tc == TypeCode.SByte ||
                   tc == TypeCode.Byte ||
                   tc == TypeCode.Int16 ||
                   tc == TypeCode.UInt16 ||
                   tc == TypeCode.Int32 ||
                   tc == TypeCode.UInt32 ||
                   tc == TypeCode.Int64 ||
                   tc == TypeCode.UInt64 ||
                   tc == TypeCode.Single ||
                   tc == TypeCode.Double ||
                   tc == TypeCode.Decimal ||
                   tc == TypeCode.DateTime;
        }

        var rightAlign = props.Select(IsRightAligned).ToArray();

        string MakeRow(IEnumerable<string> cells, bool[] rights)
        {
            var sb = new StringBuilder();
            sb.Append('|');

            int idx = 0;

            foreach (var cell in cells)
            {
                var w = widths[idx];
                var text = rights[idx]
                    ? cell.PadLeft(w)
                    : cell.PadRight(w);

                sb.Append(' ');
                sb.Append(text);
                sb.Append(' ');
                sb.Append('|');

                idx++;
            }

            return sb.ToString();
        }

        var separator = MakeSeparator();

        writer.WriteLine(separator);

        var headers = props.Select(p => p.Name).ToArray();
        writer.WriteLine(MakeRow(headers, new bool[props.Length]));

        writer.WriteLine(separator);

        foreach (var item in collection)
        {
            var cells = new string[props.Length];

            for (int i = 0; i < props.Length; i++)
            {
                var val = props[i].GetValue(item);

                cells[i] = val switch
                {
                    null => string.Empty,
                    IFormattable f when val is not string and not char
                        => f.ToString(null, culture) ?? string.Empty,
                    _ => val.ToString() ?? string.Empty
                };
            }

            writer.WriteLine(MakeRow(cells, rightAlign));
            writer.WriteLine(separator);
        }
    }
}
