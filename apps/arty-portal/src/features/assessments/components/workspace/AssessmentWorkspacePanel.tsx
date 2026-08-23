import {
    Box,
    Typography
} from "@mui/material";

interface Props {
    title: string;
    status?: string;
    children?: React.ReactNode;
}

export function AssessmentWorkspacePanel({
    title,
    status,
    children
}: Props) {
    return (
        <Box
            sx={{
                p: 2,
                border: "1px solid",
                borderColor: "divider",
                borderRadius: 2
            }}
        >
            <Typography
                variant="h6"
            >
                {title}
            </Typography>

            {
                status &&
                (
                    <Typography
                        variant="body2"
                        color="text.secondary"
                    >
                        {status}
                    </Typography>
                )
            }

            <Box sx={{ mt: 2 }}>
                {children}
            </Box>
        </Box>
    );
}
