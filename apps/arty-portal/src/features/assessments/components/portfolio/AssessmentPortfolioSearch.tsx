import {
  Box,
  TextField,
} from "@mui/material"

interface Props {
  value: string
  onChange(value:string):void
}

export default function AssessmentPortfolioSearch({
  value,
  onChange,
}:Props){

  return (
    <Box>
      <TextField
        fullWidth
        value={value}
        label="Search assessments"
        onChange={
          event =>
            onChange(event.target.value)
        }
      />
    </Box>
  )
}
