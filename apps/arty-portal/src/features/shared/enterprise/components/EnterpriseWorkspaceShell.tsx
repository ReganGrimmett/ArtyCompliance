import {
 Box,
 Typography,
} from "@mui/material"


interface Props {

 title:string

 children:React.ReactNode

}


export default function EnterpriseWorkspaceShell({
 title,
 children,
}:Props){

return (

<Box
 sx={{
  display:"flex",
  flexDirection:"column",
  gap:2,
 }}
>

<Typography
 variant="h5"
 sx={{
  fontWeight:700,
 }}
>
 {title}
</Typography>

{children}

</Box>

)

}
