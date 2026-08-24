import {
  Paper,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
} from "@mui/material"

const columns = [
  "Assessment",
  "Organization",
  "Framework",
  "Lifecycle",
  "Progress",
  "Risk",
]

export default function AssessmentPortfolioTable() {

  return (
    <Paper variant="outlined">

      <Table>

        <TableHead>

          <TableRow>

            {
              columns.map(
                column => (
                  <TableCell key={column}>
                    {column}
                  </TableCell>
                ),
              )
            }

          </TableRow>

        </TableHead>

        <TableBody />

      </Table>

    </Paper>
  )
}
