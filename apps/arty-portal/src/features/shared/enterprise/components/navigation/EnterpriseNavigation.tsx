import {
Button,
Stack,
} from "@mui/material"


import {
enterpriseNavigationItems,
} from "../../models/enterpriseNavigationModel"


export default function EnterpriseNavigation(
props:{
workspaceType:string
permissions:string[]
}
){

const visibleItems =
enterpriseNavigationItems.filter(
item=>

(
item.scope==="shared"
||
item.scope===props.workspaceType.toLowerCase()
)
&&
props.permissions.includes(item.permission)

)


return (

<Stack spacing={1}>

{
visibleItems.map(
item=>(

<Button

key={item.id}

variant="text"

>

{item.label}

</Button>

)
)
}

</Stack>

)

}
