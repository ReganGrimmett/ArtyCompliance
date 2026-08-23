import { Alert } from "@mui/material";

interface Props {
    message: string;
}

export function ErrorState({
    message
}: Props) {
    return (
        <Alert severity="error">
            {message}
        </Alert>
    );
}
