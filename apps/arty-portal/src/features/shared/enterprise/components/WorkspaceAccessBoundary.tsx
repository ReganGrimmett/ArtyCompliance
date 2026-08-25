import {
 Typography,
} from "@mui/material"


interface Props {

 allowed:boolean

 children:React.ReactNode

}


export default function WorkspaceAccessBoundary({
 allowed,
 children,
}:Props){

if(!allowed){

 return (

 <Typography>
 Permission denied
 </Typography>

 )

}


return children

}
