using System.Linq;
using System.Threading.Tasks;
using C4.Core;
using C4.Core.Lab;
using C4.Game.Ui;
using C4.Game.Views;
using Godot;

namespace C4.Game.Viz;

// Ekran "Stablo pretrage": alfa-beta iz trenutne pozicije, nacrtana čvor po čvor.
public partial class TreeScreen : Control
{
    readonly Board _board;
    TreeCanvas _canvas = null!;
    SpinBox _depth = null!;
    Label _count = null!, _details = null!;
    Task<TreeNode>? _building;

    public TreeScreen() : this(new Board()) { }

    public TreeScreen(Board board) => _board = board.Clone();

    public override void _Ready()
    {
        UiKit.FullRect(this);
        AddChild(UiKit.Background(Palette.Bg0));
        var margin = UiKit.FullRect(UiKit.Margin(20, 16));
        AddChild(margin);
        var root = UiKit.VBox(12);
        margin.AddChild(root);

        // Gornja traka
        var top = UiKit.HBox(12);
        top.AddChild(UiKit.Button("‹  Nazad", App.Back, "GhostButton"));
        top.AddChild(UiKit.Title("Stablo pretrage"));
        top.AddChild(UiKit.Muted("alfa-beta kao na slajdu · crveni = MAX, žuti = MIN"));
        top.AddChild(UiKit.Spacer());
        top.AddChild(UiKit.Label("Dubina"));
        _depth = new SpinBox { MinValue = 1, MaxValue = 5, Value = _board.MoveCount < 4 ? 3 : 4, FocusMode = FocusModeEnum.None };
        _depth.ValueChanged += _ => Build();
        top.AddChild(_depth);
        _count = UiKit.Muted("");
        top.AddChild(_count);
        top.AddChild(UiKit.Button("Uklopi", () => _canvas.FitView(), "GhostButton"));
        root.AddChild(top);

        // Legenda
        var legend = UiKit.HBox(18);
        legend.AddChild(UiKit.Muted("■ MAX (crveni na potezu)    ● MIN (žuti na potezu)    plava linija = glavna varijanta    × odsečeno    zeleni prsten = kraj partije    … = nije razvijeno"));
        root.AddChild(legend);

        // Pozicija (mala) + stablo
        var middle = UiKit.HBox(16);
        middle.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(middle);

        var mini = new BoardView { InputEnabled = false, ShowColumnScores = false, CustomMinimumSize = new Vector2(260, 230) };
        var left = UiKit.VBox(8);
        left.AddChild(UiKit.Muted("KOREN STABLA"));
        left.AddChild(mini);
        left.AddChild(UiKit.Muted($"Na potezu: {_board.ToMove.Name()}"));
        middle.AddChild(left);
        mini.SetBoard(_board, false);

        _canvas = new TreeCanvas();
        _canvas.NodeSelected += ShowDetails;
        middle.AddChild(_canvas);

        // Detalji izabranog čvora
        var card = new PanelContainer { ThemeTypeVariation = "CardPanel" };
        _details = UiKit.Label("Klikni na čvor da vidiš α, β i zašto je nešto odsečeno. Točkić = zum, prevuci = pomeri.");
        _details.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.AddChild(_details);
        root.AddChild(card);

        Build();
    }

    void Build()
    {
        if (_board.IsOver) { _count.Text = "partija je završena"; return; }
        int depth = (int)_depth.Value;
        var board = _board.Clone();
        _count.Text = "računam…";
        _building = Task.Run(() => TreeTracer.Build(board, depth, nodeCap: 1500));
    }

    public override void _Process(double delta)
    {
        if (_building is null || !_building.IsCompleted) return;
        var tree = _building.Result;
        _building = null;
        _canvas.SetTree(tree);
        int nodes = TreeTracer.CountNodes(tree);
        int pruned = CountPruned(tree);
        _count.Text = $"{nodes} čvorova · {pruned} odsečenih grana · vrednost {TreeCanvas.Short(tree.Value)}";
        // Raspored zavisi od veličine kontrole; posle prvog frejma je ona poznata
        Callable.From(_canvas.FitView).CallDeferred();
    }

    static int CountPruned(TreeNode n) => n.Pruned.Count + n.Children.Sum(CountPruned);

    void ShowDetails(TreeNode? n)
    {
        if (n is null) { _details.Text = "Klikni na čvor."; return; }
        string who = n.IsMax ? "MAX (crveni bira najveću vrednost)" : "MIN (žuti bira najmanju vrednost)";
        string move = n.Col < 0 ? "koren" : $"potez: kolona {n.Col + 1}";
        string text = $"{who} · {move} · vrednost {TreeCanvas.Short(n.Value)} · prozor pri ulasku α = {TreeCanvas.Short(n.Alpha)}, β = {TreeCanvas.Short(n.Beta)}.";

        if (n.IsTerminal) text += " Kraj partije: neko pobeđuje u sledećem potezu ili je tabla puna.";
        else if (n.IsLeaf) text += " List (dubina 0): vrednost je heuristička procena pozicije.";
        else if (n.IsCapped) text += " Nije razvijen jer je dostignut limit broja čvorova za crtanje (vrednost je procena).";

        if (n.Cutoff)
        {
            string cols = string.Join(", ", n.Pruned.Select(c => c + 1));
            text += n.IsMax
                ? $" β-ODSECANJE: MAX je već našao {TreeCanvas.Short(n.Value)} ≥ β = {TreeCanvas.Short(n.CutBeta)}. MIN iznad ima bolji izbor i nikad ne bi dozvolio ovu poziciju, pa kolone {cols} nisu ni pogledane."
                : $" α-ODSECANJE: MIN je već našao {TreeCanvas.Short(n.Value)} ≤ α = {TreeCanvas.Short(n.CutAlpha)}. MAX iznad ima bolji izbor, pa kolone {cols} nisu ni pogledane.";
        }
        _details.Text = text;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Backspace or Key.T })
        {
            App.Back();
            GetViewport().SetInputAsHandled();
        }
    }
}
