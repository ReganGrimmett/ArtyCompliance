import React from "react"


import {
Card,
CardContent,
Typography,
} from "@mui/material"


interface State {

hasError:boolean

}



export default class WorkspaceErrorBoundary extends React.Component<
React.PropsWithChildren,
State
>{

state:State={
hasError:false,
}


static getDerivedStateFromError(){

return {
hasError:true,
}

}


render(){

if(this.state.hasError){

return (

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Workspace Error

</Typography>


<Typography>

Unable to load this workspace.

</Typography>


</CardContent>

</Card>

)

}


return this.props.children

}

}
