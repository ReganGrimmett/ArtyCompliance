import {
 Box,
 TextField,
} from "@mui/material"


interface Props {

 search:string

 onSearch:(value:string)=>void

}


export default function DocumentLibraryToolbar({
 search,
 onSearch,
}:Props){

 return (

  <Box
   sx={{
    mb:2,
   }}
  >

   <TextField

    fullWidth

    placeholder="Search documents"

    value={search}

    onChange={
     event =>
      onSearch(
       event.target.value,
      )
    }

   />

  </Box>

 )

}
