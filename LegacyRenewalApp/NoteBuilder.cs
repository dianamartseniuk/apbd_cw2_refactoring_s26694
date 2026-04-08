using System.Collections.Generic;
using System.Linq;

namespace LegacyRenewalApp
{
    public class NoteBuilder
    {
        private readonly List<string> _notes = new List<string>();

        public void Add(string note)
        {
            if (!string.IsNullOrWhiteSpace(note))
            {
                _notes.Add(note);
            }
        }

        public void AddRangeFromText(string notesText)
        {
            if (string.IsNullOrWhiteSpace(notesText))
            {
                return;
            }

            var notes = notesText
                .Split(';')
                .Select(n => n.Trim())
                .Where(n => !string.IsNullOrWhiteSpace(n));

            _notes.AddRange(notes);
        }

        public string Build()
        {
            return string.Join("; ", _notes);
        }
    }
}