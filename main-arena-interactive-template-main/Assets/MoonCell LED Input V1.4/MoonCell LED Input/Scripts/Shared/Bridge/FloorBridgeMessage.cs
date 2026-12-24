using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>The kinds of Fortal Floor Bridge message this game acts on.</summary>
    public enum FloorBridgeMessageKind
    {
        /// <summary>Anything else (<c>frame</c>, <c>step</c>, <c>lift</c>, unknown): ignored.</summary>
        Other = 0,

        /// <summary><c>{ t: 'hello', cols, rows, v, steps }</c>: first on every connection and after a settings change.</summary>
        Hello,

        /// <summary><c>{ t: 'down', id, u, v, col, row, initial? }</c>: a cell starts being pressed.</summary>
        Down,

        /// <summary><c>{ t: 'up', id }</c>: released (its repeats stopped) or muted as stuck.</summary>
        Up,
    }

    /// <summary>
    /// One decoded Fortal Floor Bridge message. Shapes follow the SDK's
    /// <c>client/floor.js</c> (the bridge README is the contract). Cell ids are kept as
    /// their raw JSON text, because only equality matters and the docs do not pin down
    /// whether they are numbers or strings.
    /// </summary>
    public readonly struct FloorBridgeMessage
    {
        /// <summary>Value of an integer field the message did not carry.</summary>
        public const int Missing = -1;

        /// <summary>What the message is.</summary>
        public FloorBridgeMessageKind Kind { get; }

        /// <summary>Cell id (raw JSON token) for <c>down</c>/<c>up</c>; null otherwise.</summary>
        public string Id { get; }

        /// <summary>Floor column of a <c>down</c>, already offset by the bridge; <see cref="Missing"/> if absent.</summary>
        public int Col { get; }

        /// <summary>Floor row of a <c>down</c>; <see cref="Missing"/> if absent.</summary>
        public int Row { get; }

        /// <summary>Bridge grid width from <c>hello</c>; <see cref="Missing"/> if absent.</summary>
        public int Cols { get; }

        /// <summary>Bridge grid height from <c>hello</c>; <see cref="Missing"/> if absent.</summary>
        public int Rows { get; }

        /// <summary>Creates a decoded message.</summary>
        public FloorBridgeMessage(FloorBridgeMessageKind kind, string id, int col, int row, int cols, int rows)
        {
            Kind = kind; Id = id; Col = col; Row = row; Cols = cols; Rows = rows;
        }

        /// <summary>True for a <c>down</c> that carries an id and a whole cell.</summary>
        public bool IsCompleteDown => Kind == FloorBridgeMessageKind.Down && Id != null && Col != Missing && Row != Missing;
    }

    /// <summary>
    /// Turns the bridge's JSON text frames into <see cref="FloorBridgeMessage"/>s.
    /// Safe on any thread (JsonUtility is thread-safe).
    /// </summary>
    public static class FloorBridgeMessageParser
    {
        const string HelloType = "hello";
        const string DownType = "down";
        const string UpType = "up";

        // "id": 12  or  "id": "abc"  — the value token, quotes included for strings.
        static readonly Regex IdPattern =
            new Regex("\"id\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\"|-?[0-9.eE+-]+)", RegexOptions.Compiled);

        [Serializable]
        sealed class Dto
        {
            public string t = "";
            public int col = FloorBridgeMessage.Missing;
            public int row = FloorBridgeMessage.Missing;
            public int cols = FloorBridgeMessage.Missing;
            public int rows = FloorBridgeMessage.Missing;
        }

        /// <summary>
        /// Decodes one text frame. Malformed JSON comes back as
        /// <see cref="FloorBridgeMessageKind.Other"/>, never as an exception.
        /// </summary>
        public static FloorBridgeMessage Parse(string json)
        {
            var dto = new Dto();
            try { JsonUtility.FromJsonOverwrite(json, dto); }
            catch (ArgumentException) { return default; }

            FloorBridgeMessageKind kind = KindOf(dto.t);
            if (kind == FloorBridgeMessageKind.Other) return default;

            Match id = IdPattern.Match(json);
            return new FloorBridgeMessage(kind, id.Success ? id.Groups[1].Value : null,
                                          dto.col, dto.row, dto.cols, dto.rows);
        }

        static FloorBridgeMessageKind KindOf(string type)
        {
            if (type == HelloType) return FloorBridgeMessageKind.Hello;
            if (type == DownType) return FloorBridgeMessageKind.Down;
            if (type == UpType) return FloorBridgeMessageKind.Up;
            return FloorBridgeMessageKind.Other;
        }
    }
}
