using System;
using System.Collections.Generic;
using System.Text;

namespace ChessTwo
{
    internal class Pieces
    {
        public string Name { get; set; }
        public string Color { get; set; }

        public int Index { get; set; }
        public Pieces(string name, string color, int index)
        {
            Name = name;
            Color = color;
            Index = index;
        }
}
}
