using System;
using System.Collections.Generic;

namespace YangiLotin
{
    public enum KeyActionKind
    {
        PassThrough,
        ReplaceWith,
        UndoTo
    }

    public struct KeyAction
    {
        public KeyActionKind Kind;
        public string Text;

        public static KeyAction Pass()
        {
            return new KeyAction { Kind = KeyActionKind.PassThrough, Text = null };
        }

        public static KeyAction Replace(string text)
        {
            return new KeyAction { Kind = KeyActionKind.ReplaceWith, Text = text };
        }

        public static KeyAction Undo(string text)
        {
            return new KeyAction { Kind = KeyActionKind.UndoTo, Text = text };
        }
    }

    public sealed class ConverterEngine
    {
        private struct ReplacementRecord
        {
            public char First;
            public char Second;
            public char Replaced;
        }

        private char? _pending;
        private ReplacementRecord? _lastReplacement;

        private static readonly HashSet<char> Apostrophes = new HashSet<char>
        {
            '\'',
            '`',
            '\u2018', // ‘
            '\u2019', // ’
            '\u02BB', // ʻ
            '\u02BC'  // ʼ
        };

        private static readonly HashSet<char> Starters = new HashSet<char>
        {
            'o', 'O', 'g', 'G', 's', 'S', 'c', 'C'
        };

        public void Reset()
        {
            _pending = null;
            _lastReplacement = null;
        }

        public KeyAction HandleBackspace(bool undoEnabled)
        {
            if (undoEnabled && _lastReplacement.HasValue)
            {
                var rec = _lastReplacement.Value;
                _lastReplacement = null;
                _pending = null;
                return KeyAction.Undo(string.Concat(rec.First, rec.Second));
            }
            Reset();
            return KeyAction.Pass();
        }

        public KeyAction HandleChar(char ch)
        {
            if (_pending.HasValue)
            {
                char? replacement = MatchDigraph(_pending.Value, ch);
                if (replacement.HasValue)
                {
                    char first = _pending.Value;
                    _pending = null;
                    _lastReplacement = new ReplacementRecord
                    {
                        First = first,
                        Second = ch,
                        Replaced = replacement.Value
                    };
                    return KeyAction.Replace(replacement.Value.ToString());
                }
            }

            _lastReplacement = null;
            _pending = Starters.Contains(ch) ? (char?)ch : null;
            return KeyAction.Pass();
        }

        private static char? MatchDigraph(char first, char second)
        {
            if (Apostrophes.Contains(second))
            {
                switch (first)
                {
                    case 'o': return '\u00F6'; // ö
                    case 'O': return '\u00D6'; // Ö
                    case 'g': return '\u011F'; // ğ
                    case 'G': return '\u011E'; // Ğ
                }
            }

            if (first == 's' && second == 'h') return '\u015F'; // ş
            if (first == 'S' && (second == 'h' || second == 'H')) return '\u015E'; // Ş
            if (first == 'c' && second == 'h') return '\u00E7'; // ç
            if (first == 'C' && (second == 'h' || second == 'H')) return '\u00C7'; // Ç
            return null;
        }
    }
}
