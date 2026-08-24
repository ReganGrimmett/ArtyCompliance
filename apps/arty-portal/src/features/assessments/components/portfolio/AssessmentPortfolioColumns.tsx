import {
  Stack,
  FormControlLabel,
  Checkbox,
} from "@mui/material"

import {
  defaultAssessmentPortfolioColumns,
} from "../../models/assessmentPortfolioColumnModel"

export default function AssessmentPortfolioColumns() {

  return (
    <Stack>
      {
        defaultAssessmentPortfolioColumns.map(
          column => (
            <FormControlLabel
              key={column.id}
              control={
                <Checkbox
                  checked={column.visible}
                />
              }
              label={column.label}
            />
          ),
        )
      }
    </Stack>
  )
}
