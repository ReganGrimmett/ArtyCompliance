using Arty.Application.Artimation.Web;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

internal static class PlaywrightTableCapture
{
    internal static async Task<string> CaptureAsync(IPage page, WebRunnerStep step, CancellationToken cancellationToken, IFrame? frame = null)
    {
        WebRunnerTableRules.ValidateDefinition(step);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var table = (frame ?? page.MainFrame).Locator(step.Selector!);
            await table.WaitForAsync(new() { State = WaitForSelectorState.Visible,
                Timeout = step.TimeoutMilliseconds ?? 30000 }).WaitAsync(cancellationToken);
            // This fixed DOM reader never executes author-provided JavaScript.
            var json = await table.EvaluateAsync<string>("""
                (table, limits) => {
                    const fail = () => { throw new Error("Governed table shape or size rejected"); };
                    if (table.tagName !== "TABLE" || table.tHead?.rows.length > 1) fail();
                    const allRows = table.rows;
                    if (!allRows.length) fail();
                    const first = allRows[0];
                    const hasHeader = table.tHead?.rows.length === 1 || Array.from(first.cells).every(cell => cell.tagName === "TH");
                    const width = first.cells.length;
                    if (!width || width > limits.maxColumns) fail();
                    const start = hasHeader ? 1 : 0;
                    if (allRows.length - start > limits.maxRows) fail();
                    const read = row => {
                        if (row.cells.length !== width) fail();
                        return Array.from(row.cells, cell => {
                            if (cell.colSpan !== 1 || cell.rowSpan !== 1) fail();
                            const value = cell.innerText;
                            if (typeof value !== "string" || value.length > limits.maxCellCharacters) fail();
                            return value;
                        });
                    };
                    const columns = hasHeader ? read(first) :
                        Array.from({length:width}, (_, index) => "Column" + (index + 1));
                    const rows = [];
                    for (let index = start; index < allRows.length; index++) rows.push(read(allRows[index]));
                    return JSON.stringify({columns, rows});
                }
                """, new
                {
                    maxRows = step.MaximumRows ?? WebRunnerTableRules.MaximumRows,
                    maxColumns = step.MaximumColumns ?? WebRunnerTableRules.MaximumColumns,
                    maxCellCharacters = WebRunnerTableRules.MaximumCellCharacters
                }).WaitAsync(cancellationToken);
            return WebRunnerTableRules.ValidateCapturedJson(json, step);
        }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
}
