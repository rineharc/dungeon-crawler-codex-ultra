using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Starfall
{
    public static partial class Dungeon
    {
        // A compact, ordered JSON representation. Only validated ASCII identifiers are legal
        // string values, so encoder differences between Unity and modern .NET don't affect bytes.
        public static string Json(Map m)
        {
            var b = new StringBuilder(8192);
            string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
            string Id(string value)
            {
                Require(IsId(value), "Invalid identifier in map");
                return value;
            }
            void Array<T>(string name, T[] values, Action<T> write)
            {
                b.Append(",\"").Append(name).Append("\":[");
                for (int i = 0; i < values.Length; i++)
                {
                    if (i != 0) b.Append(',');
                    write(values[i]);
                }
                b.Append(']');
            }

            b.Append($"{{\"schema\":{Num(m.schema)},\"generator\":\"{Id(m.generator)}\",\"content\":\"{Id(m.content)}\",\"rules\":\"{Id(m.rules)}\",\"seed\":{Num(m.seed)}");
            Array("rooms", m.rooms, r => b.Append($"{{\"id\":\"{Id(r.id)}\",\"x\":{Num(r.x)},\"y\":{Num(r.y)},\"rotation\":{Num(r.rotation)}}}"));
            Array("joins", m.joins, j => b.Append($"{{\"a\":{Num(j.a)},\"b\":{Num(j.b)}}}"));
            Array("markers", m.markers, s => b.Append($"{{\"kind\":\"{Id(s.kind)}\",\"room\":{Num(s.room)},\"x\":{Num(s.x)},\"y\":{Num(s.y)}}}"));
            Array("gates", m.gates, g =>
            {
                b.Append($"{{\"join\":{Num(g.join)}");
                Array("switches", g.switches, index => b.Append(Num(index)));
                b.Append('}');
            });
            return b.Append('}').ToString();
        }

        public static string Hash(string json)
        {
            using (var sha = SHA256.Create())
            {
                var digest = sha.ComputeHash(Encoding.UTF8.GetBytes(json));
                return BitConverter.ToString(digest).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
