public static class SeatSorter
{
    public static List<string> SortSeats(IEnumerable<string> seats)
    {
        return seats
            .OrderBy(s => s, new NaturalSeatComparer())
            .ToList();
    }

    private class NaturalSeatComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (string.IsNullOrEmpty(x) || string.IsNullOrEmpty(y))
                return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);

            // Split into row (letters) and column (numbers)
            var xMatch = System.Text.RegularExpressions.Regex.Match(x, @"^([A-Za-z]+)(\d+)$");
            var yMatch = System.Text.RegularExpressions.Regex.Match(y, @"^([A-Za-z]+)(\d+)$");

            if (!xMatch.Success || !yMatch.Success)
                return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);

            var xRow = xMatch.Groups[1].Value;
            var xCol = int.Parse(xMatch.Groups[2].Value);
            var yRow = yMatch.Groups[1].Value;
            var yCol = int.Parse(yMatch.Groups[2].Value);

            // Compare rows first, then columns
            var rowCompare = string.Compare(xRow, yRow, StringComparison.OrdinalIgnoreCase);
            return rowCompare != 0 ? rowCompare : xCol.CompareTo(yCol);
        }
    }
}