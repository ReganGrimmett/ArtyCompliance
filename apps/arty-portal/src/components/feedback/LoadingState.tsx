import { Box, CircularProgress } from "@mui/material";

export function LoadingState() {
    return (
        <Box
            sx={{
                display: "flex",
                justifyContent: "center",
                p: 4
            }}
        >
            <CircularProgress />
        </Box>
    );
}
