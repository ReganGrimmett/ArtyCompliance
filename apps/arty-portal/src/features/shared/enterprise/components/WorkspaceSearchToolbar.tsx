import {
  Button,
  Stack,
  TextField,
} from "@mui/material"


type Props = {
  search:string
  onSearch:(value:string)=>void
  placeholder?:string
  onOpenFilters?:()=>void
  onRefresh?:()=>void
}


export default function WorkspaceSearchToolbar({
  search,
  onSearch,
  placeholder="Search workspace",
  onOpenFilters,
  onRefresh,
}:Props){
  return (
    <Stack
      direction={{
        xs:"column",
        sm:"row",
      }}
      spacing={1.5}
      sx={{
        alignItems:{
          xs:"stretch",
          sm:"center",
        },
      }}
    >
      <TextField
        fullWidth
        size="small"
        placeholder={placeholder}
        value={search}
        onChange={
          event =>
            onSearch(
              event.target.value,
            )
        }
        slotProps={{
          htmlInput: {
            "aria-label":placeholder,
          },
        }}
      />

      {
        onOpenFilters && (
          <Button
            variant="outlined"
            onClick={onOpenFilters}
          >
            Filters
          </Button>
        )
      }

      {
        onRefresh && (
          <Button
            variant="outlined"
            onClick={onRefresh}
          >
            Refresh
          </Button>
        )
      }
    </Stack>
  )
}
