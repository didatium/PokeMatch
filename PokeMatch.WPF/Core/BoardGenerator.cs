using PokeMatch.WPF.Models;

namespace PokeMatch.WPF.Core
{
    /// <summary>
    /// Một bước của lời giải: ăn hai ô tại hai toạ độ này (theo [hàng, cột]).
    /// Toạ độ là vị trí TẠI THỜI ĐIỂM của bước đó (đã tính các lần dồn thẻ của những bước trước).
    /// </summary>
    public readonly record struct SolutionStep(GridPoint First, GridPoint Second);

    /// <summary>Bàn cờ vừa sinh cùng một lời giải hợp lệ (thứ tự ăn từng cặp để dọn sạch bàn).</summary>
    public sealed record GeneratedBoard(BoardModel Board, IReadOnlyList<SolutionStep> Solution);

    /// <summary>
    /// Sinh bàn cờ ĐẢM BẢO GIẢI ĐƯỢC HẾT VÁN, theo đúng luật dồn thẻ của level.
    ///
    /// Ý tưởng: mô phỏng một ván chơi thật rồi dùng chính nó làm đáp án.
    ///  1. Bắt đầu từ bàn đầy các ô "chưa có loại".
    ///  2. Lặp: chọn ngẫu nhiên hai ô đang nối được nhau (≤ 2 góc rẽ, theo <see cref="PathFinder"/>),
    ///     ăn chúng, rồi dồn thẻ theo luật level (<see cref="GravityEngine"/>) y như lúc chơi thật.
    ///     Ghi lại cặp theo VỊ TRÍ GỐC của hai thẻ (theo dõi qua các lần dồn).
    ///  3. Sau khi ăn hết, gán mỗi cặp một loại Pokemon (hai thẻ của cặp cùng Id).
    ///
    /// Chơi đúng thứ tự đã ghi thì mỗi lượt cặp tiếp theo luôn nối được => dọn sạch bàn.
    /// Khả năng nối chỉ phụ thuộc vị trí thẻ còn lại, không phụ thuộc loại Pokemon.
    ///
    /// Lưu ý: đảm bảo này đúng tại thời điểm sinh/xáo. Nếu người chơi ăn "lệch" thứ tự đáp án, bàn có thể
    /// bị bí; khi đó <see cref="PathFinder.CheckAvailableMoves"/> phát hiện và <see cref="ShuffleRemaining"/> xếp lại.
    /// </summary>
    public static class BoardGenerator
    {
        // Thực tế mô phỏng không bao giờ bị kẹt; vòng thử lại chỉ là lưới an toàn.
        private const int MaxPairingAttempts = 50;

        private sealed record PairingStep(SolutionStep Step, GridPoint OriginFirst, GridPoint OriginSecond);

        // ---------- Sinh bàn cờ mới ----------

        /// <summary>Sinh bàn cờ giải được, dùng các loại Pokemon có Id từ 1 đến <paramref name="typeCount"/>.</summary>
        public static BoardModel GenerateBoard(int rows, int columns, int typeCount,
            Random? random = null, LevelRule rule = LevelRule.Static) =>
            GenerateBoardWithSolution(rows, columns, typeCount, random, rule).Board;

        /// <summary>Sinh bàn cờ giải được từ danh sách Id Pokemon cho phép (vd: tên file sprite).</summary>
        public static BoardModel GenerateBoard(int rows, int columns, IReadOnlyList<int> typeIds,
            Random? random = null, LevelRule rule = LevelRule.Static) =>
            GenerateBoardWithSolution(rows, columns, typeIds, random, rule).Board;

        public static GeneratedBoard GenerateBoardWithSolution(int rows, int columns, int typeCount,
            Random? random = null, LevelRule rule = LevelRule.Static)
        {
            if (typeCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(typeCount), "typeCount phải > 0.");

            return GenerateBoardWithSolution(rows, columns, Enumerable.Range(1, typeCount).ToList(), random, rule);
        }

        /// <summary>
        /// Sinh bàn cờ giải được kèm lời giải.
        /// - rows * columns phải chẵn (mỗi Id xuất hiện theo cặp).
        /// - Các cặp được chia đều (vòng tròn) cho các loại; nếu nhiều loại hơn số cặp thì chỉ dùng một phần ngẫu nhiên.
        /// - <paramref name="rule"/>: luật dồn thẻ của level mà lời giải phải tuân theo.
        /// </summary>
        public static GeneratedBoard GenerateBoardWithSolution(int rows, int columns,
            IReadOnlyList<int> typeIds, Random? random = null, LevelRule rule = LevelRule.Static)
        {
            if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows), "rows phải > 0.");
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns), "columns phải > 0.");
            if ((rows * columns) % 2 != 0)
                throw new ArgumentException("rows * columns phải chẵn để chia được thành các cặp.");
            ArgumentNullException.ThrowIfNull(typeIds);
            if (typeIds.Count == 0)
                throw new ArgumentException("Cần ít nhất 1 loại Pokemon.", nameof(typeIds));
            if (typeIds.Any(id => id <= TileModel.EmptyId))
                throw new ArgumentException("Id Pokemon phải > 0.", nameof(typeIds));
            if (typeIds.Distinct().Count() != typeIds.Count)
                throw new ArgumentException("Danh sách Id không được trùng lặp.", nameof(typeIds));

            random ??= Random.Shared;
            int pairCount = rows * columns / 2;

            // 1) Chia vị trí thành các cặp theo một ván mô phỏng.
            var allCells = new List<GridPoint>(rows * columns);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                    allCells.Add(new GridPoint(r, c));
            var pairing = BuildPairing(rows, columns, allCells, rule, random);

            // 2) Gán loại Pokemon cho từng cặp.
            var types = typeIds.ToList();
            Shuffle(types, random);
            var pairIds = new List<int>(pairCount);
            for (int i = 0; i < pairCount; i++)
                pairIds.Add(types[i % types.Count]);
            Shuffle(pairIds, random);
            pairIds = ReduceAdjacentMatches(pairIds, pairing, rows, columns, random);

            var board = new BoardModel(rows, columns);
            for (int i = 0; i < pairing.Count; i++)
            {
                board.SetTile(pairing[i].OriginFirst.Row, pairing[i].OriginFirst.Col, pairIds[i]);
                board.SetTile(pairing[i].OriginSecond.Row, pairing[i].OriginSecond.Col, pairIds[i]);
            }

            return new GeneratedBoard(board, pairing.Select(p => p.Step).ToList());
        }

        // ---------- Xáo trộn ----------

        /// <summary>
        /// Hoán đổi ngẫu nhiên loại Pokemon của các thẻ còn lại (giữ nguyên vị trí các ô trống),
        /// bảo đảm sau đó có ÍT NHẤT MỘT nước đi hợp lệ. Dùng khi bế tắc hoặc khi người chơi bấm Shuffle.
        /// Mọi thẻ còn lại về trạng thái Normal. Tập hợp các Id còn lại không đổi.
        /// </summary>
        /// <param name="rule">
        /// Luật dồn thẻ của level. Với <see cref="LevelRule.Static"/> lời giải trả về dọn sạch được cả bàn;
        /// với level có dồn thẻ, lời giải vẫn dọn sạch được nếu người chơi đi đúng thứ tự (có tính cả dồn thẻ).
        /// </param>
        /// <returns>Lời giải mới (rỗng nếu bàn đã sạch).</returns>
        /// <exception cref="InvalidOperationException">Có Id xuất hiện số lẻ lần (dữ liệu bàn cờ không hợp lệ).</exception>
        public static IReadOnlyList<SolutionStep> ShuffleRemaining(BoardModel board,
            Random? random = null, LevelRule rule = LevelRule.Static)
        {
            ArgumentNullException.ThrowIfNull(board);
            random ??= Random.Shared;

            var remaining = board.GetRemainingTiles().ToList();
            if (remaining.Count == 0) return Array.Empty<SolutionStep>();

            // Mỗi Id còn n ô => n/2 cặp.
            var pairIds = new List<int>(remaining.Count / 2);
            foreach (var group in remaining.GroupBy(t => t.Id))
            {
                int count = group.Count();
                if (count % 2 != 0)
                    throw new InvalidOperationException($"Id {group.Key} còn {count} ô (lẻ), không thể ghép thành cặp.");
                for (int i = 0; i < count / 2; i++) pairIds.Add(group.Key);
            }
            Shuffle(pairIds, random);

            var cells = remaining.Select(t => new GridPoint(t.Y, t.X)).ToList();
            var pairing = BuildPairing(board.Rows, board.Columns, cells, rule, random);
            pairIds = ReduceAdjacentMatches(pairIds, pairing, board.Rows, board.Columns, random);

            for (int i = 0; i < pairing.Count; i++)
            {
                foreach (var p in new[] { pairing[i].OriginFirst, pairing[i].OriginSecond })
                {
                    var tile = board[p.Row, p.Col];
                    tile.Id = pairIds[i];
                    tile.State = TileState.Normal;
                }
            }
            return pairing.Select(p => p.Step).ToList();
        }

        // ---------- Kiểm tra lời giải ----------

        /// <summary>
        /// Chạy lại <paramref name="solution"/> trên một bản sao của bàn cờ bằng đúng luật của <see cref="PathFinder"/>
        /// và luật dồn thẻ <paramref name="rule"/>. True nếu mọi bước đều ăn được và cuối cùng bàn sạch hoàn toàn.
        /// Không làm thay đổi <paramref name="board"/>.
        /// </summary>
        public static bool IsValidSolution(BoardModel board, IReadOnlyList<SolutionStep> solution,
            LevelRule rule = LevelRule.Static)
        {
            ArgumentNullException.ThrowIfNull(board);
            ArgumentNullException.ThrowIfNull(solution);

            var copy = board.Clone();
            foreach (var step in solution)
            {
                if (!copy.IsInside(step.First.Row, step.First.Col) || !copy.IsInside(step.Second.Row, step.Second.Col))
                    return false;

                var a = copy[step.First.Row, step.First.Col];
                var b = copy[step.Second.Row, step.Second.Col];
                if (PathFinder.FindPath(copy, a, b) == null) return false;
                copy.RemovePair(a, b);
                GravityEngine.Apply(copy, rule);
            }
            return copy.IsCleared;
        }

        // ---------- Nội bộ ----------

        /// <summary>
        /// Mô phỏng ván chơi trên các vị trí <paramref name="cells"/> (số lượng chẵn, các ô còn lại coi như trống):
        /// liên tục chọn hai ô nối được, ăn, rồi dồn thẻ theo <paramref name="rule"/>.
        /// Trả về các cặp theo đúng thứ tự ăn, kèm vị trí gốc của hai thẻ.
        /// </summary>
        private static List<PairingStep> BuildPairing(int rows, int columns, IReadOnlyList<GridPoint> cells,
            LevelRule rule, Random random)
        {
            for (int attempt = 0; attempt < MaxPairingAttempts; attempt++)
            {
                // Bàn nháp: mọi ô cùng Id = 1 để chỉ xét khả năng nối theo vị trí.
                var scratch = new BoardModel(rows, columns);
                var origin = new GridPoint[rows, columns];
                foreach (var cell in cells)
                {
                    scratch.SetTile(cell.Row, cell.Col, 1);
                    origin[cell.Row, cell.Col] = cell;
                }

                var steps = new List<PairingStep>(cells.Count / 2);
                int remainingCount = cells.Count;
                bool stuck = false;

                while (remainingCount > 0)
                {
                    var live = scratch.GetRemainingTiles().ToList();
                    Shuffle(live, random);

                    if (!TryFindConnectablePair(scratch, live, origin, out int i, out int j))
                    {
                        stuck = true;
                        break;
                    }

                    var a = live[i];
                    var b = live[j];
                    steps.Add(new PairingStep(
                        new SolutionStep(new GridPoint(a.Y, a.X), new GridPoint(b.Y, b.X)),
                        origin[a.Y, a.X],
                        origin[b.Y, b.X]));

                    a.Delete();
                    b.Delete();
                    remainingCount -= 2;

                    var moves = GravityEngine.Apply(scratch, rule);
                    if (moves.Count > 0) ApplyMovesToOrigin(origin, moves);
                }

                if (!stuck) return steps;
            }

            throw new InvalidOperationException(
                $"Không dựng được lời giải cho bàn cờ {rows}x{columns} sau {MaxPairingAttempts} lần thử.");
        }

        private static List<int> ReduceAdjacentMatches(List<int> pairIds, IReadOnlyList<PairingStep> pairing,
            int rows, int columns, Random random)
        {
            if (pairIds.Count < 2) return pairIds;

            var pairAt = new int[rows, columns];
            for (int i = 0; i < pairing.Count; i++)
            {
                pairAt[pairing[i].OriginFirst.Row, pairing[i].OriginFirst.Col] = i + 1;
                pairAt[pairing[i].OriginSecond.Row, pairing[i].OriginSecond.Col] = i + 1;
            }

            var edges = new List<(int First, int Second)>();
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int current = pairAt[r, c] - 1;
                if (current < 0) continue;
                if (r + 1 < rows && pairAt[r + 1, c] > 0)
                    edges.Add((current, pairAt[r + 1, c] - 1));
                if (c + 1 < columns && pairAt[r, c + 1] > 0)
                    edges.Add((current, pairAt[r, c + 1] - 1));
            }

            int Score(IReadOnlyList<int> assignment)
            {
                int score = 0;
                foreach (var (first, second) in edges)
                    if (assignment[first] == assignment[second]) score++;
                return score;
            }

            // First solve the zero-adjacency constraint with a bounded capacity-aware DSATUR search.
            // If it finds no assignment, the fallback below minimizes the count.
            var neighbors = Enumerable.Range(0, pairIds.Count).Select(_ => new HashSet<int>()).ToArray();
            var incidentEdges = Enumerable.Range(0, pairIds.Count).Select(_ => new List<int>()).ToArray();
            bool hasSelfConflict = false;
            foreach (var (first, second) in edges)
            {
                if (first == second)
                {
                    hasSelfConflict = true;
                    continue;
                }
                neighbors[first].Add(second);
                neighbors[second].Add(first);
                incidentEdges[first].Add(second);
                incidentEdges[second].Add(first);
            }

            var colors = pairIds.Distinct().ToArray();
            var capacities = colors.Select(color => pairIds.Count(id => id == color)).ToArray();
            var assigned = Enumerable.Repeat(-1, pairIds.Count).ToArray();
            int visited = 0;
            const int SearchLimit = 20_000;

            bool FindZeroAdjacency(int assignedCount)
            {
                if (assignedCount == assigned.Length) return true;
                if (++visited > SearchLimit) return false;

                int next = -1;
                int bestSaturation = -1;
                int bestDegree = -1;
                for (int node = 0; node < assigned.Length; node++)
                {
                    if (assigned[node] >= 0) continue;
                    var used = new HashSet<int>();
                    foreach (int neighbor in neighbors[node])
                        if (assigned[neighbor] >= 0) used.Add(assigned[neighbor]);
                    int saturation = used.Count;
                    if (saturation > bestSaturation || saturation == bestSaturation && neighbors[node].Count > bestDegree)
                    {
                        next = node;
                        bestSaturation = saturation;
                        bestDegree = neighbors[node].Count;
                    }
                }

                var unavailable = new HashSet<int>();
                foreach (int neighbor in neighbors[next])
                    if (assigned[neighbor] >= 0) unavailable.Add(assigned[neighbor]);

                foreach (int colorIndex in Enumerable.Range(0, colors.Length)
                             .Where(i => capacities[i] > 0 && !unavailable.Contains(i))
                             .OrderByDescending(i => capacities[i]))
                {
                    assigned[next] = colorIndex;
                    capacities[colorIndex]--;

                    bool hasOptions = true;
                    for (int node = 0; node < assigned.Length && hasOptions; node++)
                    {
                        if (assigned[node] >= 0) continue;
                        bool canColor = false;
                        foreach (int color in Enumerable.Range(0, colors.Length))
                        {
                            if (capacities[color] <= 0) continue;
                            if (neighbors[node].Any(n => assigned[n] == color)) continue;
                            canColor = true;
                            break;
                        }
                        if (!canColor) hasOptions = false;
                    }

                    if (hasOptions && FindZeroAdjacency(assignedCount + 1)) return true;
                    capacities[colorIndex]++;
                    assigned[next] = -1;
                    if (visited > SearchLimit) return false;
                }
                return false;
            }

            if (!hasSelfConflict && FindZeroAdjacency(0))
                return assigned.Select(colorIndex => colors[colorIndex]).ToList();

            var best = pairIds.ToList();
            int bestScore = Score(best);
            int iterations = pairIds.Count >= 80 ? 24000 : 10000;
            for (int restart = 0; restart < 4 && bestScore > 0; restart++)
            {
                var candidate = restart == 0 ? pairIds.ToList() : best.ToList();
                if (restart > 0) Shuffle(candidate, random);
                int score = Score(candidate);
                for (int step = 0; step < iterations && score > 0; step++)
                {
                    int first = random.Next(candidate.Count);
                    int second = random.Next(candidate.Count - 1);
                    if (second >= first) second++;

                    int firstId = candidate[first];
                    int secondId = candidate[second];
                    if (firstId == secondId) continue;

                    // Only edges touching the swapped pair can change their contribution.
                    int delta = 0;
                    foreach (int neighbor in incidentEdges[first])
                    {
                        if (neighbor == second) continue;
                        delta += (secondId == candidate[neighbor] ? 1 : 0) - (firstId == candidate[neighbor] ? 1 : 0);
                    }
                    foreach (int neighbor in incidentEdges[second])
                    {
                        if (neighbor == first) continue;
                        delta += (firstId == candidate[neighbor] ? 1 : 0) - (secondId == candidate[neighbor] ? 1 : 0);
                    }

                    (candidate[first], candidate[second]) = (candidate[second], candidate[first]);

                    int nextScore = score + delta;
                    double progress = (double)step / iterations;
                    double temperature = 2.0 * (1.0 - progress) + 0.02;
                    bool accept = nextScore <= score || random.NextDouble() < Math.Exp((score - nextScore) / temperature);
                    if (accept)
                    {
                        score = nextScore;
                        if (score < bestScore)
                        {
                            best = candidate.ToList();
                            bestScore = score;
                        }
                    }
                    else
                    {
                        (candidate[first], candidate[second]) = (candidate[second], candidate[first]);
                    }
                }
            }
            return best;
        }

        private static void ApplyMovesToOrigin(GridPoint[,] origin, IReadOnlyList<TileMove> moves)
        {
            // Đọc hết trước rồi mới ghi để các thẻ trong cùng cột không ghi đè lẫn nhau.
            var carried = new GridPoint[moves.Count];
            for (int k = 0; k < moves.Count; k++)
                carried[k] = origin[moves[k].From.Row, moves[k].From.Col];

            for (int k = 0; k < moves.Count; k++)
                origin[moves[k].To.Row, moves[k].To.Col] = carried[k];
        }

        private static bool TryFindConnectablePair(BoardModel scratch, IReadOnlyList<TileModel> tiles,
            GridPoint[,] origin, out int i, out int j)
        {
            int adjacentFirst = -1;
            int adjacentSecond = -1;
            for (i = 0; i < tiles.Count; i++)
            {
                for (j = i + 1; j < tiles.Count; j++)
                {
                    if (!PathFinder.CanConnect(scratch, tiles[i], tiles[j])) continue;
                    var firstOrigin = origin[tiles[i].Y, tiles[i].X];
                    var secondOrigin = origin[tiles[j].Y, tiles[j].X];
                    if (Math.Abs(firstOrigin.Row - secondOrigin.Row) + Math.Abs(firstOrigin.Col - secondOrigin.Col) > 1)
                        return true;
                    if (adjacentFirst < 0)
                    {
                        adjacentFirst = i;
                        adjacentSecond = j;
                    }
                }
            }
            if (adjacentFirst >= 0)
            {
                i = adjacentFirst;
                j = adjacentSecond;
                return true;
            }
            i = j = -1;
            return false;
        }

        /// <summary>Fisher–Yates.</summary>
        private static void Shuffle<T>(IList<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
