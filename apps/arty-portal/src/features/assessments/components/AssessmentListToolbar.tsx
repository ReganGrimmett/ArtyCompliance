import {
    Stack,
    TextField,
    MenuItem,
} from "@mui/material";

export default function AssessmentListToolbar(
    {
        search,
        status,
        onSearchChange,
        onStatusChange,
    }: {
        search: string;
        status: string;
        onSearchChange: (value: string) => void;
        onStatusChange: (value: string) => void;
    },
) {
    return (
        <Stack
            direction={{
                xs: "column",
                md: "row",
            }}
            spacing={2}
        >
            <TextField
                fullWidth
                label="Search assessments"
                value={search}
                onChange={event =>
                    onSearchChange(
                        event.target.value,
                    )
                }
            />

            <TextField
                select
                label="Status"
                value={status}
                onChange={event =>
                    onStatusChange(
                        event.target.value,
                    )
                }
                sx={{
                    minWidth: 180,
                }}
            >
                <MenuItem value="">
                    All
                </MenuItem>

                {
                    [
                        "Scheduled",
                        "In Progress",
                        "Delayed",
                        "At Risk",
                        "Completed",
                    ].map(item => (
                        <MenuItem
                            key={item}
                            value={item}
                        >
                            {item}
                        </MenuItem>
                    ))
                }
            </TextField>
        </Stack>
    );
}
