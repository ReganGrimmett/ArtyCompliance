import {
Stack,
TextField,
} from "@mui/material"


interface Props {

search:string

onSearchChange:(value:string)=>void

}



export default function EnterpriseFilterBar({

search,

onSearchChange,

}:Props){

return (

<Stack

sx={{
gap:2,
}}

>

<TextField

size="small"

label="Search"

value={search}

onChange={
event=>onSearchChange(
event.target.value
)
}

/>

</Stack>

)

}
