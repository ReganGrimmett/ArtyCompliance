import {
 Box,
 MenuItem,
 TextField,
} from "@mui/material"


interface Props {

 status:string

 onChange:(value:string)=>void

}


export default function DocumentLibraryFilters({
 status,
 onChange,
}:Props){

 return (

  <Box>

   <TextField
    select
    label="Status"
    value={status}
    onChange={
     event =>
      onChange(
       event.target.value,
      )
    }
   >

    <MenuItem value="">
     All
    </MenuItem>

    <MenuItem value="Draft">
     Draft
    </MenuItem>

    <MenuItem value="Approved">
     Approved
    </MenuItem>

    <MenuItem value="Archived">
     Archived
    </MenuItem>

   </TextField>

  </Box>

 )

}
