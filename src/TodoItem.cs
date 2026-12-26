using System;

namespace TodoApp
{
    public sealed class TodoItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public bool Completed { get; set; }
        public string CreatedAt { get; set; }
        public string UpdatedAt { get; set; }
        public string CompletedAt { get; set; }

        public TodoItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = string.Empty;
            Completed = false;
            string now = NowIso();
            CreatedAt = now;
            UpdatedAt = now;
            CompletedAt = null;
        }

        public static string NowIso()
        {
            return DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz");
        }

        public static TodoItem Create(string title)
        {
            string now = NowIso();
            TodoItem item = new TodoItem();
            item.Id = Guid.NewGuid().ToString("N");
            item.Title = title;
            item.Completed = false;
            item.CreatedAt = now;
            item.UpdatedAt = now;
            item.CompletedAt = null;
            return item;
        }

        public void SetCompleted(bool completed)
        {
            string now = NowIso();
            Completed = completed;
            CompletedAt = completed ? now : null;
            UpdatedAt = now;
        }

        public void Touch()
        {
            UpdatedAt = NowIso();
        }
    }
}
