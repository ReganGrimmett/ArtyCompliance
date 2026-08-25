import {
    Card,
    CardContent,
    CircularProgress,
    Stack,
    Typography,
} from "@mui/material"

import {
    useEffect,
    useState,
} from "react"

import {
    getDashboardReadModel,
    type DashboardReadModel,
} from "../../services/dashboardService"


interface Props {

    organizationId:
        string | null

}


export default function DashboardRuntimeMetrics({
    organizationId,
}: Props) {

    const [
        model,
        setModel,
    ] =
        useState<DashboardReadModel | null>(
            null,
        )


    const [
        loading,
        setLoading,
    ] =
        useState(false)


    useEffect(() => {

        if (!organizationId) {
            return
        }


        let active = true


        const timer =
            window.setTimeout(
                () => {

                    void (
                        async () => {

                            if (!active) {
                                return
                            }


                            setLoading(true)


                            try {

                                const result =
                                    await getDashboardReadModel(
                                        organizationId,
                                    )


                                if (active) {
                                    setModel(result)
                                }

                            }
                            catch {

                                if (active) {
                                    setModel(null)
                                }

                            }
                            finally {

                                if (active) {
                                    setLoading(false)
                                }

                            }

                        }
                    )()

                },
                0,
            )


        return () => {

            active = false

            window.clearTimeout(timer)

        }

    }, [
        organizationId,
    ])


    if (loading) {

        return (
            <CircularProgress
                size={24}
            />
        )

    }


    if (!model) {

        return null

    }


    return (

        <Stack spacing={2}>

            <Card
                variant="outlined"
            >

                <CardContent>

                    <Typography
                        sx={{
                            fontWeight: 700,
                        }}
                    >
                        Runtime Dashboard Metrics
                    </Typography>


                    <Typography>
                        Active Assessments: {model.activeAssessments}
                    </Typography>


                    <Typography>
                        Readiness: {model.readinessPercent}%
                    </Typography>


                    <Typography>
                        Evidence Health: {model.evidenceHealthPercent}%
                    </Typography>


                    <Typography>
                        Open Findings: {model.openFindings}
                    </Typography>

                </CardContent>

            </Card>

        </Stack>

    )

}
