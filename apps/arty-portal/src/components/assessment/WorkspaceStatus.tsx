import { Box, Chip, Typography } from "@mui/material";

interface Props {
    status: string;
}

export function WorkspaceStatus({
    status
}: Props) {
    return (
        <Box>
            <Typography
                variant="caption"
                color="text.secondary"
            >
                Status
            </Typography>

            <Box sx={{ mt: 1 }}>
                <Chip label={status} />
            </Box>
        </Box>
    );
}
