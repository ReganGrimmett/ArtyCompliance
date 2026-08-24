import {
  Button,
  Stack,
  TextField,
} from "@mui/material"


interface Props {
  search: string
  onSearchChange: (
    value: string,
  ) => void
  onExpandAll: () => void
  onCollapseAll: () => void
}


export default function AssessmentRequirementToolbar({
  search,
  onSearchChange,
  onExpandAll,
  onCollapseAll,
}: Props) {

  return (
    <Stack
      direction={{
        xs: "column",
        md: "row",
      }}
      spacing={2}
    >

      <TextField
        size="small"
        placeholder="Search requirements..."
        value={search}
        onChange={(event) =>
          onSearchChange(event.target.value)
        }
      />


      <Button
        variant="outlined"
        onClick={onExpandAll}
      >
        Expand All
      </Button>


      <Button
        variant="outlined"
        onClick={onCollapseAll}
      >
        Collapse All
      </Button>


    </Stack>
  )
}
