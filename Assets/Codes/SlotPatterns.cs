using System.Collections.Generic;

// One winning pattern found on the 5-reel grid.
public class SlotWin
{
    public string name;
    public int multiplier;
    public int iconValue; // icon index + 1 (summed for patterns made of two lines)
    public List<int> cells = new List<int>(); // encoded as reel * 3 + cell

    public int Payout(int bet)
    {
        return bet * multiplier * iconValue;
    }
}

// Winning rules of the slot machine: payout = bet x pattern x icon.
// The grid is grid[reel, cell]; reels go left to right, cells go top to bottom.
// Patterns stack: five in a line also pays for the threes inside it.
public static class SlotPatterns
{
    public const int Reels = 5;
    public const int Cells = 3;

    public static List<SlotWin> Evaluate(int[,] grid)
    {
        var wins = new List<SlotWin>();

        for (int cell = 0; cell < Cells; cell++)
        {
            for (int reel = 0; reel <= Reels - 3; reel++)
                Check(wins, grid, "Horizontal 3", 1, At(reel, cell), At(reel + 1, cell), At(reel + 2, cell));

            Check(wins, grid, "Horizontal 5", 6, Line(cell));
        }

        for (int reel = 0; reel <= Reels - 3; reel++)
        {
            Check(wins, grid, "Diagonal 3", 2, At(reel, 0), At(reel + 1, 1), At(reel + 2, 2));
            Check(wins, grid, "Diagonal 3", 2, At(reel, 2), At(reel + 1, 1), At(reel + 2, 0));
            Check(wins, grid, "Diamond", 4, At(reel, 1), At(reel + 1, 0), At(reel + 1, 2), At(reel + 2, 1));
            Check(wins, grid, "Cross", 5, At(reel + 1, 1), At(reel, 0), At(reel, 2), At(reel + 2, 0), At(reel + 2, 2));
        }

        bool up = Check(wins, grid, "Pyramid", 3, At(0, 2), At(1, 1), At(2, 0), At(3, 1), At(4, 2));
        bool down = Check(wins, grid, "Pyramid", 3, At(0, 0), At(1, 1), At(2, 2), At(3, 1), At(4, 0));
        if (up && down)
            Check(wins, grid, "Dual Pyramid", 8, At(0, 2), At(1, 1), At(2, 0), At(3, 1), At(4, 2), At(0, 0), At(2, 2), At(4, 0));

        Check(wins, grid, "Infinity", 7, At(0, 1), At(1, 0), At(1, 2), At(3, 0), At(3, 2), At(4, 1));
        Check(wins, grid, "Chromosome", 9, At(2, 1), At(0, 0), At(1, 0), At(3, 0), At(4, 0), At(0, 2), At(1, 2), At(3, 2), At(4, 2));

        // Parallel 10: the top and bottom lines are both full; they may hold different icons.
        if (Same(grid, Line(0)) && Same(grid, Line(2)))
        {
            var win = new SlotWin { name = "Parallel 10", multiplier = 10, iconValue = grid[0, 0] + grid[0, 2] + 2 };
            win.cells.AddRange(Line(0));
            win.cells.AddRange(Line(2));
            wins.Add(win);
        }
        return wins;
    }

    static int At(int reel, int cell)
    {
        return reel * Cells + cell;
    }

    static int[] Line(int cell)
    {
        return new[] { At(0, cell), At(1, cell), At(2, cell), At(3, cell), At(4, cell) };
    }

    static bool Same(int[,] grid, int[] cells)
    {
        int icon = grid[cells[0] / Cells, cells[0] % Cells];
        foreach (int c in cells)
            if (grid[c / Cells, c % Cells] != icon) return false;
        return true;
    }

    static bool Check(List<SlotWin> wins, int[,] grid, string name, int multiplier, params int[] cells)
    {
        if (!Same(grid, cells)) return false;
        var win = new SlotWin { name = name, multiplier = multiplier, iconValue = grid[cells[0] / Cells, cells[0] % Cells] + 1 };
        win.cells.AddRange(cells);
        wins.Add(win);
        return true;
    }
}
