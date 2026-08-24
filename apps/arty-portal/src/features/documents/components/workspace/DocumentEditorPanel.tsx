import {
 Box,
 TextField,
 Typography,
} from "@mui/material"


interface Props {

 value:string

 onChange:(value:string)=>void

}


export default function DocumentEditorPanel({
 value,
 onChange,
}:Props){

 return (

  <Box>

   <Typography
    variant="h6"
    sx={{
     fontWeight:700,
     mb:2,
    }}
   >
    Document Editor
   </Typography>


   <TextField

    multiline

    minRows={12}

    fullWidth

    value={value}

    onChange={
     event =>
      onChange(
       event.target.value,
      )
    }

   />

  </Box>

 )

}
