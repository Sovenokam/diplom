using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PythonGames.TextEditor
{
    public sealed class PythonSyntaxHighlighter
    {
        private readonly HashSet<string> _keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "False", "None", "True", "and", "as", "assert", "async", "await",
            "break", "class", "continue", "def", "del", "elif", "else", "except",
            "finally", "for", "from", "global", "if", "import", "in", "is",
            "lambda", "nonlocal", "not", "or", "pass", "raise", "return",
            "try", "while", "with", "yield"
        };

        private readonly HashSet<string> _builtins = new HashSet<string>(StringComparer.Ordinal)
        {
            "abs", "bool", "dict", "float", "int", "len", "list", "object",
            "print", "range", "set", "str", "super", "tuple", "type"
        };

        private readonly StringBuilder _builder = new StringBuilder(1024);
        private PythonSyntaxTheme _theme;

        public PythonSyntaxHighlighter(PythonSyntaxTheme theme) => SetTheme(theme);

        public void SetTheme(PythonSyntaxTheme theme)
        {
            _theme = theme != null ? theme : PythonSyntaxTheme.CreateRuntimeFallback();
        }

        public string Highlight(string source)
        {
            if (string.IsNullOrEmpty(source))
            {
                return string.Empty;
            }

            _builder.Clear();
            var length = source.Length;
            var i = 0;

            while (i < length)
            {
                var c = source[i];

                if (c == '#')
                {
                    AppendColoredToken(ReadComment(source, ref i), _theme.CommentColor);
                }
                else if (c == '"' || c == '\'')
                {
                    AppendColoredToken(ReadString(source, ref i), _theme.StringColor);
                }
                else if (char.IsDigit(c))
                {
                    AppendColoredToken(ReadNumber(source, ref i), _theme.NumberColor);
                }
                else if (IsIdentifierStart(c))
                {
                    var token = ReadIdentifier(source, ref i);
                    if (_keywords.Contains(token))
                    {
                        AppendColoredToken(token, _theme.KeywordColor);
                    }
                    else if (_builtins.Contains(token))
                    {
                        AppendColoredToken(token, _theme.BuiltinColor);
                    }
                    else
                    {
                        _builder.Append(token);
                    }
                }
                else
                {
                    _builder.Append(EscapeRichChar(c));
                    i++;
                }
            }

            return _builder.ToString();
        }

        private string ReadComment(string source, ref int index)
        {
            var start = index;
            while (index < source.Length && source[index] != '\n')
            {
                index++;
            }

            return EscapeRichText(source.Substring(start, index - start));
        }

        private string ReadString(string source, ref int index)
        {
            var quote = source[index];
            var start = index;
            var length = source.Length;
            var triple = index + 2 < length && source[index + 1] == quote && source[index + 2] == quote;

            if (triple)
            {
                index += 3;
            }
            else
            {
                index++;
            }

            while (index < length)
            {
                if (source[index] == '\\')
                {
                    index = Mathf.Min(length, index + 2);
                    continue;
                }

                if (triple)
                {
                    if (index + 2 < length && source[index] == quote && source[index + 1] == quote && source[index + 2] == quote)
                    {
                        index += 3;
                        break;
                    }
                }
                else if (source[index] == quote)
                {
                    index++;
                    break;
                }

                index++;
            }

            return EscapeRichText(source.Substring(start, Mathf.Min(index, length) - start));
        }

        private string ReadNumber(string source, ref int index)
        {
            var start = index;
            var length = source.Length;
            var hasDot = false;

            while (index < length)
            {
                var c = source[index];
                if (char.IsDigit(c) || c == '_')
                {
                    index++;
                    continue;
                }

                if (!hasDot && c == '.')
                {
                    hasDot = true;
                    index++;
                    continue;
                }

                break;
            }

            return EscapeRichText(source.Substring(start, index - start));
        }

        private string ReadIdentifier(string source, ref int index)
        {
            var start = index;
            var length = source.Length;
            index++;

            while (index < length)
            {
                var c = source[index];
                if (char.IsLetterOrDigit(c) || c == '_')
                {
                    index++;
                    continue;
                }

                break;
            }

            return EscapeRichText(source.Substring(start, index - start));
        }

        private void AppendColoredToken(string token, Color color)
        {
            _builder.Append("<color=#");
            _builder.Append(ColorUtility.ToHtmlStringRGB(color));
            _builder.Append('>');
            _builder.Append(token);
            _builder.Append("</color>");
        }

        private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';

        private static string EscapeRichText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
            {
                sb.Append(EscapeRichChar(c));
            }

            return sb.ToString();
        }

        private static string EscapeRichChar(char c)
        {
            // Визуализируем табуляцию как "->", чтобы было видно уровни отступов.
            return c switch
            {
                '<' => "&lt;",
                '>' => "&gt;",
                '&' => "&amp;",
                '\t' => "->",
                _ => c.ToString()
            };
        }
    }
}

