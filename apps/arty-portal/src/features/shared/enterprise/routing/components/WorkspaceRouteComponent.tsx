import {
Suspense,
} from "react"


import {
resolveWorkspaceComponent,
} from "../registry/workspaceComponentRegistry"


import UnauthorizedWorkspaceAccess from "../../components/security/UnauthorizedWorkspaceAccess"



interface WorkspaceRouteComponentProps {

route:string

}



export default function WorkspaceRouteComponent({

route,

}:WorkspaceRouteComponentProps){


const definition =
resolveWorkspaceComponent(route)



if(!definition){

return <UnauthorizedWorkspaceAccess />

}


const Component =
definition.component



return (

<Suspense fallback={

<div>

Loading workspace...

</div>

}>

<Component />

</Suspense>

)

}
