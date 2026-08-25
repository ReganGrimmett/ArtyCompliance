import {
    Stack,
    Typography,
} from "@mui/material"

import {
    useEnterpriseWorkspaceRegistry,
} from "../hooks/useEnterpriseWorkspaceRegistry"


interface Props {

    onSelect?:
        (
            workspaceId:string,
        )=>void

}


export default function EnterpriseWorkspaceLauncher({
    onSelect,
}:Props){

    const {
        workspaces,
    } =
    useEnterpriseWorkspaceRegistry()


    return (

        <Stack
            spacing={1.5}
        >

        {
            workspaces.map(
                workspace => (

                    <Stack
                        key={workspace.id}
                        onClick={
                            ()=>onSelect?.(
                                workspace.id,
                            )
                        }
                        sx={{
                            cursor:
                                onSelect
                                ? "pointer"
                                : "default",
                        }}
                    >

                    <Typography
                        sx={{
                            fontWeight:700,
                        }}
                    >
                        {workspace.title}
                    </Typography>

                    <Typography
                        color="text.secondary"
                    >
                        {workspace.description}
                    </Typography>

                    </Stack>

                ),
            )
        }

        </Stack>

    )

}
