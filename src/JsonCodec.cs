using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;

namespace TodoApp
{
    public static class JsonCodec
    {
        public static string Serialize(IList<TodoItem> items)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("[");
            if (items != null && items.Count > 0)
            {
                sb.Append("\r\n");
                for (int i = 0; i < items.Count; i++)
                {
                    TodoItem item = items[i];
                    sb.Append("  {\r\n");
                    sb.Append("    \"id\": ");
                    AppendJsonString(sb, item.Id ?? Guid.NewGuid().ToString("N"));
                    sb.Append(",\r\n");
                    sb.Append("    \"title\": ");
                    AppendJsonString(sb, item.Title ?? string.Empty);
                    sb.Append(",\r\n");
                    sb.Append("    \"completed\": ");
                    sb.Append(item.Completed ? "true" : "false");
                    sb.Append(",\r\n");
                    sb.Append("    \"createdAt\": ");
                    AppendJsonString(sb, item.CreatedAt ?? TodoItem.NowIso());
                    sb.Append(",\r\n");
                    sb.Append("    \"updatedAt\": ");
                    AppendJsonString(sb, item.UpdatedAt ?? TodoItem.NowIso());
                    sb.Append(",\r\n");
                    sb.Append("    \"completedAt\": ");
                    if (string.IsNullOrEmpty(item.CompletedAt))
                    {
                        sb.Append("null");
                    }
                    else
                    {
                        AppendJsonString(sb, item.CompletedAt);
                    }
                    sb.Append("\r\n  }");
                    if (i < items.Count - 1)
                    {
                        sb.Append(",");
                    }
                    sb.Append("\r\n");
                }
            }
            sb.Append("]\r\n");
            return sb.ToString();
        }

        public static List<TodoItem> Deserialize(string json)
        {
            List<TodoItem> result = new List<TodoItem>();
            if (string.IsNullOrWhiteSpace(json))
            {
                return result;
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            object parsed = serializer.DeserializeObject(json);

            IEnumerable rawList = parsed as IEnumerable;
            if (rawList == null || parsed is string || parsed is IDictionary<string, object>)
            {
                throw new FormatException("todos.json must contain a JSON array of tasks.");
            }

            HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object entry in rawList)
            {
                IDictionary<string, object> map = entry as IDictionary<string, object>;
                if (map == null)
                {
                    continue;
                }

                string title = GetString(map, "title");
                if (title == null)
                {
                    title = GetString(map, "text");
                }
                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }

                string id = GetString(map, "id");
                if (string.IsNullOrWhiteSpace(id) || seenIds.Contains(id))
                {
                    id = Guid.NewGuid().ToString("N");
                }
                seenIds.Add(id);

                bool completed = GetBool(map, "completed");
                if (!map.ContainsKey("completed") && map.ContainsKey("done"))
                {
                    completed = GetBool(map, "done");
                }

                string now = TodoItem.NowIso();
                string createdAt = GetString(map, "createdAt");
                if (string.IsNullOrWhiteSpace(createdAt))
                {
                    createdAt = now;
                }
                string updatedAt = GetString(map, "updatedAt");
                if (string.IsNullOrWhiteSpace(updatedAt))
                {
                    updatedAt = createdAt;
                }
                string completedAt = GetString(map, "completedAt");
                if (string.IsNullOrWhiteSpace(completedAt) || !completed)
                {
                    completedAt = null;
                }

                TodoItem item = new TodoItem();
                item.Id = id;
                item.Title = title.Trim();
                item.Completed = completed;
                item.CreatedAt = createdAt;
                item.UpdatedAt = updatedAt;
                item.CompletedAt = completedAt;
                result.Add(item);
            }

            return result;
        }

        private static string GetString(IDictionary<string, object> map, string key)
        {
            object value;
            if (!map.TryGetValue(key, out value) || value == null)
            {
                return null;
            }
            return Convert.ToString(value);
        }

        private static bool GetBool(IDictionary<string, object> map, string key)
        {
            object value;
            if (!map.TryGetValue(key, out value) || value == null)
            {
                return false;
            }
            if (value is bool)
            {
                return (bool)value;
            }
            bool parsed;
            if (bool.TryParse(Convert.ToString(value), out parsed))
            {
                return parsed;
            }
            return false;
        }

        private static void AppendJsonString(StringBuilder sb, string value)
        {
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
