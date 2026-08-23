import { Box, Typography } from "@mui/material";
import type { ReactNode } from "react";

interface Props {
    title: string;
    subtitle?: string;
    actions?: ReactNode;
    children: ReactNode;
}

export function WorkspacePage({
    title,
    subtitle,
    actions,
    children
}: Props) {
    return (
        <Box
            sx={{
                width: "100%",
                p: {
                    xs: 2,
                    md: 3
                }
            }}
        >
            <Box
                sx={{
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "flex-start",
                    mb: 3,
                    gap: 2
                }}
            >
                <Box>
                    <Typography variant="h4">
                        {title}
                    </Typography>

                    {subtitle && (
                        <Typography
                            color="text.secondary"
                        >
                            {subtitle}
                        </Typography>
                    )}
                </Box>

                {actions}
            </Box>

            {children}
        </Box>
    );
}
