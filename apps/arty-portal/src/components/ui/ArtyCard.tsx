import { Card, CardContent, Typography } from "@mui/material";
import type { ReactNode } from "react";

interface Props {
    title?: string;
    children: ReactNode;
}

export function ArtyCard({ title, children }: Props) {
    return (
        <Card>
            <CardContent>
                {title && (
                    <Typography
                        variant="h6"
                        sx={{ mb: 2 }}
                    >
                        {title}
                    </Typography>
                )}

                {children}
            </CardContent>
        </Card>
    );
}
