import {
  MenuItem,
  Select,
} from "@mui/material"


export type WorkspaceSavedViewOption = {
  id:string
  name:string
}


type Props = {
  views:WorkspaceSavedViewOption[]
  value?:string
  onChange:(value:string)=>void
}


export default function WorkspaceSavedViewSelector({
  views,
  value,
  onChange,
}:Props){
  return (
    <Select
      size="small"
      value={value ?? ""}
      displayEmpty
      inputProps={{
        "aria-label":"Saved workspace view",
      }}
      onChange={
        event =>
          onChange(
            event.target.value,
          )
      }
      sx={{
        minWidth:200,
      }}
    >
      <MenuItem value="">
        All Items
      </MenuItem>

      {
        views.map(
          view=>(
            <MenuItem
              key={view.id}
              value={view.id}
            >
              {view.name}
            </MenuItem>
          )
        )
      }
    </Select>
  )
}
