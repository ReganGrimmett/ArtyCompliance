import { Box, Typography } from "@mui/material";

interface Props {
    label: string;
    value: string | number;
}

export function MetricCard({
    label,
    value
}: Props) {
    return (
        <Box
            sx={{
                p: 2,
                borderRadius: 2,
                border: "1px solid",
                borderColor: "divider"
            }}
        >
            <Typography
                variant="body2"
                color="text.secondary"
            >
                {label}
            </Typography>

            <Typography
                variant="h5"
                sx={{ mt: 1 }}
            >
                {value}
            </Typography>
        </Box>
    );
}
