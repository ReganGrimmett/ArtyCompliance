import {
    Button,
} from "@mui/material"


import {
    useNavigate,
} from "react-router-dom"


import {
    buildOrganizationWorkspacePath,
} from "../organizationWorkspaceNavigation"



interface Props {

    organizationId:
        string

}



export default function OrganizationWorkspaceLink({
    organizationId,
}:Props){


const navigate =
    useNavigate()



return (

<Button
size="small"
onClick={() =>
    navigate(
        buildOrganizationWorkspacePath(
            {
                organizationId,
            },
        ),
    )
}
>

Open Workspace

</Button>

)

}
