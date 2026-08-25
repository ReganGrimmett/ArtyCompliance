import UnauthorizedWorkspaceAccess from "../components/security/UnauthorizedWorkspaceAccess"


interface PermissionGuardProps {

requiredPermission:string

permissions:string[]

children:React.ReactNode

}



export default function PermissionGuard({

requiredPermission,

permissions,

children,

}:PermissionGuardProps){


if(
!permissions.includes(requiredPermission)
){

return <UnauthorizedWorkspaceAccess />

}


return <>{children}</>


}
