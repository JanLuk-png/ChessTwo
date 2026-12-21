using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChessTwo
{
    public partial class MainWindow : Window
    {
        private readonly (string? piece, string? color)[] board = new (string?, string?)[64];
        private readonly Border[] squares = new Border[64];
        private readonly TextBlock[] labels = new TextBlock[64];
        private readonly Image[] pieceImages = new Image[64];

        private int moveCount = 0;
        private int enPassantTarget = -1;

        private bool whiteKingMoved = false;
        private bool blackKingMoved = false;
        private bool whiteLeftRookMoved = false;
        private bool whiteRightRookMoved = false;
        private bool blackLeftRookMoved = false;
        private bool blackRightRookMoved = false;

        private bool gameOver = false;
        private bool boardFlipped = false;

        private Border? selectedSquare = null;
        private Brush? previousBrush = null;

        private static readonly Brush DarkSquareBrush = new SolidColorBrush(Color.FromRgb(2, 52, 63));
        private static readonly Brush LightSquareBrush = new SolidColorBrush(Color.FromRgb(240, 237, 204));
        private static readonly Brush DarkHighlightBrush = new SolidColorBrush(Color.FromRgb(123, 164, 103));
        private static readonly Brush LightHighlightBrush = new SolidColorBrush(Color.FromRgb(243, 242, 143));

        private const string PiecesFolder = @"C:\Users\Margad\source\repos\huss\huss\Pieces";

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            BuildBoardControls();
            InitializeBoard();
            PrintBoard();
        }

        private void BuildBoardControls()
        {
            BoardGrid.Children.Clear();

            for (int i = 0; i < 64; i++)
            {
                int row = i / 8;
                int col = i % 8;
                bool isDark = (row + col) % 2 == 0;

                var label = new TextBlock
                {
                    Text = i.ToString(),
                    Foreground = isDark ? Brushes.White : Brushes.Black,
                    Margin = new Thickness(4, 2, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    IsHitTestVisible = false
                };

                var img = new Image
                {
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(4)
                };

                var grid = new Grid();
                grid.Children.Add(label);
                grid.Children.Add(img);

                var square = new Border
                {
                    Tag = i,
                    Background = isDark ? DarkSquareBrush : LightSquareBrush,
                    Child = grid
                };
                square.MouseLeftButtonDown += Square_MouseLeftButtonDown;

                squares[i] = square;
                labels[i] = label;
                pieceImages[i] = img;
                BoardGrid.Children.Add(square);
            }
        }

        public void InitializeBoard()
        {
            Array.Clear(board, 0, board.Length);

            board[0] = ("rook", "b");
            board[1] = ("knight", "b");
            board[2] = ("bishop", "b");
            board[3] = ("queen", "b");
            board[4] = ("king", "b");
            board[5] = ("bishop", "b");
            board[6] = ("knight", "b");
            board[7] = ("rook", "b");
            for (int i = 8; i < 16; i++) board[i] = ("pawn", "b");

            board[56] = ("rook", "w");
            board[57] = ("knight", "w");
            board[58] = ("bishop", "w");
            board[59] = ("queen", "w");
            board[60] = ("king", "w");
            board[61] = ("bishop", "w");
            board[62] = ("knight", "w");
            board[63] = ("rook", "w");
            for (int i = 48; i < 56; i++) board[i] = ("pawn", "w");
        }

        public void PrintBoard()
        {
            for (int i = 0; i < 64; i++)
                UpdateSquare(i);
        }

        private void UpdateSquare(int index)
        {
            var (piece, color) = board[index];
            if (piece == null || color == null)
            {
                pieceImages[index].Source = null;
                return;
            }

            string path = Path.Combine(PiecesFolder, $"{color}{piece}.png");
            if (!File.Exists(path))
            {
                pieceImages[index].Source = null;
                return;
            }

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();

            pieceImages[index].Source = bitmap;
        }

        private void Square_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (gameOver || sender is not Border clickedSquare)
                return;

            int clickedIndex = (int)clickedSquare.Tag;

            if (selectedSquare == null)
            {
                if (board[clickedIndex].piece == null) return;
                if (moveCount % 2 == 0 && board[clickedIndex].color != "w") return;
                if (moveCount % 2 != 0 && board[clickedIndex].color != "b") return;

                selectedSquare = clickedSquare;
                previousBrush = clickedSquare.Background;
                clickedSquare.Background = ((clickedIndex / 8 + clickedIndex % 8) % 2 == 0)
                    ? DarkHighlightBrush
                    : LightHighlightBrush;
                return;
            }

            int fromIndex = (int)selectedSquare.Tag;

            if (fromIndex == clickedIndex)
            {
                selectedSquare.Background = previousBrush;
                selectedSquare = null;
                return;
            }

            MovePiece(fromIndex, clickedIndex);

            selectedSquare.Background = previousBrush;
            selectedSquare = null;
        }

        private void MovePiece(int fromIndex, int toIndex)
        {
            if (gameOver || !IsLegalMove(fromIndex, toIndex))
                return;

            string? piece = board[fromIndex].piece;
            string? color = board[fromIndex].color;
            if (piece == null || color == null)
                return;

            int oldEnPassant = enPassantTarget;

            bool isEnPassant =
                piece == "pawn" &&
                toIndex == oldEnPassant &&
                board[toIndex].piece == null &&
                Math.Abs(fromIndex % 8 - toIndex % 8) == 1;

            bool isCastling =
                piece == "king" &&
                Math.Abs(fromIndex - toIndex) == 2;

            if (toIndex == 56 && board[toIndex].piece == "rook") whiteLeftRookMoved = true;
            if (toIndex == 63 && board[toIndex].piece == "rook") whiteRightRookMoved = true;
            if (toIndex == 0 && board[toIndex].piece == "rook") blackLeftRookMoved = true;
            if (toIndex == 7 && board[toIndex].piece == "rook") blackRightRookMoved = true;

            if (piece == "king")
            {
                if (color == "w") whiteKingMoved = true;
                else blackKingMoved = true;
            }

            if (fromIndex == 56) whiteLeftRookMoved = true;
            if (fromIndex == 63) whiteRightRookMoved = true;
            if (fromIndex == 0) blackLeftRookMoved = true;
            if (fromIndex == 7) blackRightRookMoved = true;

            board[toIndex] = board[fromIndex];
            board[fromIndex] = (null, null);

            if (isEnPassant)
            {
                int direction = color == "w" ? -1 : 1;
                board[toIndex - direction * 8] = (null, null);
            }

            if (isCastling)
            {
                int rookFrom = toIndex > fromIndex ? fromIndex + 3 : fromIndex - 4;
                int rookTo = toIndex > fromIndex ? fromIndex + 1 : fromIndex - 1;
                board[rookTo] = board[rookFrom];
                board[rookFrom] = (null, null);
            }

            enPassantTarget = (piece == "pawn" && Math.Abs(fromIndex - toIndex) == 16)
                ? (fromIndex + toIndex) / 2
                : -1;

            moveCount++;
            FlipBoard();

            UpdateSquare(fromIndex);
            UpdateSquare(toIndex);

            if (isEnPassant)
            {
                int direction = color == "w" ? -1 : 1;
                UpdateSquare(toIndex - direction * 8);
            }

            if (isCastling)
            {
                int rookFrom = toIndex > fromIndex ? fromIndex + 3 : fromIndex - 4;
                int rookTo = toIndex > fromIndex ? fromIndex + 1 : fromIndex - 1;
                UpdateSquare(rookFrom);
                UpdateSquare(rookTo);
            }

            CheckGameStatus();
        }

        private void FlipBoard()
        {
            boardFlipped = !boardFlipped;
            BoardGrid.Children.Clear();

            for (int i = 0; i < 64; i++)
            {
                int index = boardFlipped ? 63 - i : i;
                BoardGrid.Children.Add(squares[index]);
            }
        }

        private bool IsValidPawnMove(int from, int to, string color)
        {
            int direction = color == "w" ? -1 : 1;
            int rowDiff = to / 8 - from / 8;
            int colDiff = to % 8 - from % 8;

            if (colDiff == 0 && rowDiff == direction && board[to].piece == null)
                return true;

            int startingRow = color == "w" ? 6 : 1;
            if (colDiff == 0 && from / 8 == startingRow && rowDiff == 2 * direction &&
                board[to].piece == null && board[from + direction * 8].piece == null)
                return true;

            if (Math.Abs(colDiff) == 1 && rowDiff == direction &&
                board[to].piece != null && board[to].color != color)
                return true;

            if (Math.Abs(colDiff) == 1 && rowDiff == direction &&
                to == enPassantTarget && board[to].piece == null)
            {
                int capturedPawn = to - direction * 8;
                return board[capturedPawn].piece == "pawn" && board[capturedPawn].color != color;
            }

            return false;
        }

        private bool IsValidRookMove(int from, int to) =>
            (from / 8 == to / 8 || from % 8 == to % 8) && IsPathClear(from, to);

        private bool IsValidBishopMove(int from, int to) =>
            Math.Abs(from / 8 - to / 8) == Math.Abs(from % 8 - to % 8) && IsPathClear(from, to);

        private bool IsValidQueenMove(int from, int to) =>
            IsValidRookMove(from, to) || IsValidBishopMove(from, to);

        private bool IsValidKingMove(int from, int to) =>
            Math.Abs(from / 8 - to / 8) <= 1 && Math.Abs(from % 8 - to % 8) <= 1;

        private bool IsValidKnightMove(int from, int to)
        {
            int r = Math.Abs(from / 8 - to / 8);
            int c = Math.Abs(from % 8 - to % 8);
            return (r == 2 && c == 1) || (r == 1 && c == 2);
        }

        private bool IsPathClear(int from, int to)
        {
            int rowStep = Math.Sign(to / 8 - from / 8);
            int colStep = Math.Sign(to % 8 - from % 8);
            int row = from / 8 + rowStep;
            int col = from % 8 + colStep;

            while (row != to / 8 || col != to % 8)
            {
                if (board[row * 8 + col].piece != null)
                    return false;
                row += rowStep;
                col += colStep;
            }
            return true;
        }

        private int FindKing(string color)
        {
            for (int i = 0; i < 64; i++)
                if (board[i].piece == "king" && board[i].color == color)
                    return i;
            return -1;
        }

        private bool IsSquareAttacked(int square, string byColor)
        {
            int targetRow = square / 8;
            int targetCol = square % 8;

            for (int i = 0; i < 64; i++)
            {
                if (board[i].piece == null || board[i].color != byColor)
                    continue;

                int rowDiff = targetRow - i / 8;
                int colDiff = targetCol - i % 8;

                switch (board[i].piece)
                {
                    case "pawn":
                        int dir = byColor == "w" ? -1 : 1;
                        if (rowDiff == dir && Math.Abs(colDiff) == 1) return true;
                        break;
                    case "rook":
                        if ((rowDiff == 0 || colDiff == 0) && IsPathClear(i, square)) return true;
                        break;
                    case "bishop":
                        if (Math.Abs(rowDiff) == Math.Abs(colDiff) && IsPathClear(i, square)) return true;
                        break;
                    case "queen":
                        if ((rowDiff == 0 || colDiff == 0 || Math.Abs(rowDiff) == Math.Abs(colDiff)) && IsPathClear(i, square)) return true;
                        break;
                    case "king":
                        if (Math.Abs(rowDiff) <= 1 && Math.Abs(colDiff) <= 1) return true;
                        break;
                    case "knight":
                        if ((Math.Abs(rowDiff) == 2 && Math.Abs(colDiff) == 1) ||
                            (Math.Abs(rowDiff) == 1 && Math.Abs(colDiff) == 2)) return true;
                        break;
                }
            }
            return false;
        }

        private bool IsInCheck(string color)
        {
            int kingIndex = FindKing(color);
            if (kingIndex == -1) return false;
            return IsSquareAttacked(kingIndex, color == "w" ? "b" : "w");
        }

        private bool CanCastle(int from, int to, string color)
        {
            if (IsInCheck(color)) return false;

            int row = color == "w" ? 7 : 0;
            string opp = color == "w" ? "b" : "w";
            if (from != row * 8 + 4) return false;

            if (to == row * 8 + 2)
            {
                if (color == "w" && (whiteKingMoved || whiteLeftRookMoved)) return false;
                if (color == "b" && (blackKingMoved || blackLeftRookMoved)) return false;
                if (board[row * 8].piece != "rook" || board[row * 8].color != color) return false;
                if (board[row * 8 + 1].piece != null || board[row * 8 + 2].piece != null || board[row * 8 + 3].piece != null) return false;
                return !IsSquareAttacked(row * 8 + 3, opp) && !IsSquareAttacked(row * 8 + 2, opp);
            }

            if (to == row * 8 + 6)
            {
                if (color == "w" && (whiteKingMoved || whiteRightRookMoved)) return false;
                if (color == "b" && (blackKingMoved || blackRightRookMoved)) return false;
                if (board[row * 8 + 7].piece != "rook" || board[row * 8 + 7].color != color) return false;
                if (board[row * 8 + 5].piece != null || board[row * 8 + 6].piece != null) return false;
                return !IsSquareAttacked(row * 8 + 5, opp) && !IsSquareAttacked(row * 8 + 6, opp);
            }

            return false;
        }

        private bool IsPseudoLegalMove(int from, int to)
        {
            if (from == to || board[from].piece == null || board[from].color == null) return false;
            string color = board[from].color!;
            if (board[to].piece != null && board[to].color == color) return false;

            return board[from].piece switch
            {
                "pawn" => IsValidPawnMove(from, to, color),
                "rook" => IsValidRookMove(from, to),
                "bishop" => IsValidBishopMove(from, to),
                "queen" => IsValidQueenMove(from, to),
                "king" => Math.Abs(from - to) == 2 ? CanCastle(from, to, color) : IsValidKingMove(from, to),
                "knight" => IsValidKnightMove(from, to),
                _ => false
            };
        }

        private bool IsLegalMove(int from, int to)
        {
            if (!IsPseudoLegalMove(from, to)) return false;

            string color = board[from].color!;
            string piece = board[from].piece!;
            var savedBoard = new (string? piece, string? color)[64];
            Array.Copy(board, savedBoard, 64);

            int direction = color == "w" ? -1 : 1;
            bool enPassant = piece == "pawn" && Math.Abs(from % 8 - to % 8) == 1 && board[to].piece == null && to == enPassantTarget;
            bool castling = piece == "king" && Math.Abs(to - from) == 2;

            board[to] = board[from];
            board[from] = (null, null);

            if (enPassant)
                board[to - direction * 8] = (null, null);

            if (castling)
            {
                if (to > from) { board[to - 1] = board[to + 1]; board[to + 1] = (null, null); }
                else { board[to + 1] = board[to - 2]; board[to - 2] = (null, null); }
            }

            bool legal = !IsInCheck(color);
            Array.Copy(savedBoard, board, 64);
            return legal;
        }

        private bool HasLegalMoves(string color)
        {
            for (int from = 0; from < 64; from++)
            {
                if (board[from].piece == null || board[from].color != color) continue;
                for (int to = 0; to < 64; to++)
                    if (IsLegalMove(from, to)) return true;
            }
            return false;
        }

        private void CheckGameStatus()
        {
            string currentColor = moveCount % 2 == 0 ? "w" : "b";
            string player = currentColor == "w" ? "White" : "Black";
            bool inCheck = IsInCheck(currentColor);

            if (!HasLegalMoves(currentColor))
            {
                MessageBox.Show(inCheck
                    ? $"{player} is in checkmate! Game over."
                    : $"{player} has no legal moves left. Stalemate! Game over.");
                gameOver = true;
            }
        }
    }
}