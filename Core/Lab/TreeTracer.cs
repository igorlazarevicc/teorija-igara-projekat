using C4.Core.AI;

namespace C4.Core.Lab;

// Jedan čvor stabla pretrage, za crtanje.
public sealed class TreeNode
{
    public int Col = -1;                // potez kojim se stiglo ovde (-1 u korenu)
    public int Depth;                   // udaljenost od korena
    public bool IsMax;                  // na potezu crveni (MAX) ili žuti (MIN)
    public int Alpha, Beta;             // prozor (α, β) pri ULASKU u čvor, iz ugla crvenog
    public int Value;                   // vrednost koju je čvor vratio, iz ugla crvenog
    public bool IsTerminal;             // kraj partije (pobeda u 1 ili puna tabla)
    public bool IsLeaf;                 // dubina 0: heuristička ocena
    public bool IsCapped;               // nije razvijen jer je dostignut limit broja čvorova
    public bool Cutoff;                 // u ovom čvoru je bilo odsecanje
    public int CutAlpha, CutBeta;       // α i β u trenutku odsecanja
    public bool OnPv;                   // deo glavne varijante
    public List<TreeNode> Children = [];
    public List<int> Pruned = [];       // potezi koji nisu ni pogledani zbog odsecanja
}

// Ponavlja ALFA-BETU sa slajda (MAX/MIN oblik) i usput pamti celo stablo.
// Igra koristi Searcher (koji ide mnogo dublje); ovo je za prikaz "kao na vežbama".
public static class TreeTracer
{
    public static TreeNode Build(Board root, int depth, int nodeCap = 1500, Evaluator? eval = null)
    {
        var t = new Tracer(root.Clone(), eval ?? new Evaluator(), nodeCap);
        var node = t.Visit(-1, depth, -Score.Inf, Score.Inf, 0);
        MarkPv(node);
        return node;
    }

    sealed class Tracer(Board b, Evaluator eval, int cap)
    {
        int _count;

        public TreeNode Visit(int col, int depth, int alpha, int beta, int ply)
        {
            _count++;
            var n = new TreeNode { Col = col, Depth = ply, IsMax = b.ToMove == Player.Red, Alpha = alpha, Beta = beta };

            if (b.IsFull) { n.IsTerminal = true; n.Value = 0; return n; }
            if (b.CanWinNow())
            {
                int win = Score.Win - (ply + 1);
                n.IsTerminal = true;
                n.Value = n.IsMax ? win : -win;
                return n;
            }
            if (depth == 0 || (_count >= cap && ply > 0))
            {
                n.IsLeaf = depth == 0;
                n.IsCapped = depth > 0;
                n.Value = eval.Evaluate(b, Player.Red);
                return n;
            }

            int v = n.IsMax ? -Score.Inf : Score.Inf;
            int[] order = Moves.CenterOrder.Where(b.CanPlay).ToArray();
            for (int i = 0; i < order.Length; i++)
            {
                int c = order[i];
                b.Play(c);
                var child = Visit(c, depth - 1, alpha, beta, ply + 1);
                b.Undo();
                n.Children.Add(child);

                if (n.IsMax) { v = Math.Max(v, child.Value); alpha = Math.Max(alpha, v); }
                else { v = Math.Min(v, child.Value); beta = Math.Min(beta, v); }

                if (beta <= alpha)
                {
                    n.Cutoff = true;
                    n.CutAlpha = alpha;
                    n.CutBeta = beta;
                    for (int j = i + 1; j < order.Length; j++) n.Pruned.Add(order[j]);
                    break;
                }
            }
            n.Value = v;
            return n;
        }
    }

    // Glavna varijanta: od korena prati dete čija je vrednost jednaka vrednosti roditelja.
    static void MarkPv(TreeNode root)
    {
        var n = root;
        n.OnPv = true;
        while (n.Children.Count > 0)
        {
            var next = n.Children.FirstOrDefault(c => c.Value == n.Value);
            if (next is null) break;
            next.OnPv = true;
            n = next;
        }
    }

    public static int CountNodes(TreeNode n) => 1 + n.Children.Sum(CountNodes);
}
