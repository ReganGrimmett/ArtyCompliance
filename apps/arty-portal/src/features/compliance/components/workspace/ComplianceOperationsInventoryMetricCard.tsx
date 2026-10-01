import {
  Box,
  Card,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import type {
  ReactNode,
} from 'react'

type Props = {
  ariaLabel: string
  label: string
  value:
    number
    | null
  detail: string
  indicator: ReactNode
  icon: ReactNode
  accent: string
  pressed?: boolean
  onClick: () => void
}

export default function
  ComplianceOperationsInventoryMetricCard(
    props:
      Props,
  ) {
  // STEP240_ASSET_INVENTORY_CANONICAL_METRIC_CARD

  return (
    <Card
      component="button"
      type="button"
      aria-label={
        props.ariaLabel
      }
      aria-pressed={
        props.pressed
      }
      onClick={
        props.onClick
      }
      sx={{
        appearance:
          'none',
        width:
          '100%',
        minWidth:
          0,
        height:
          '100%',
        p:
          0,
        textAlign:
          'left',
        font:
          'inherit',
        color:
          'inherit',
        bgcolor:
          'background.paper',
        border:
          '1px solid',
        borderColor:
          'divider',
        borderRadius:
          2.5,
        cursor:
          'pointer',
        transition:
          'transform 150ms ease, box-shadow 150ms ease, border-color 150ms ease',
        '&:hover': {
          transform:
            'translateY(-2px)',
          boxShadow:
            4,
          borderColor:
            props.accent,
        },
        '&:focus-visible': {
          outline:
            '3px solid',
          outlineColor:
            'primary.main',
          outlineOffset:
            2,
        },
      }}
    >
      <CardContent
        sx={{
          p:
            2,
          '&:last-child': {
            pb:
              2,
          },
        }}
      >
        <Stack
          spacing={1.5}
        >
          <Stack
            direction="row"
            spacing={1.25}
            sx={{
              alignItems:
                'center',
            }}
          >
            <Box
              sx={{
                width:
                  38,
                height:
                  38,
                borderRadius:
                  2,
                display:
                  'grid',
                placeItems:
                  'center',
                color:
                  props.accent,
                bgcolor:
                  'action.hover',
                flexShrink:
                  0,
                '& svg': {
                  fontSize:
                    22,
                },
              }}
            >
              {
                props.icon
              }
            </Box>

            <Typography
              variant="subtitle2"
              color="text.secondary"
              sx={{
                fontWeight:
                  800,
                letterSpacing:
                  0.15,
              }}
            >
              {
                props.label
              }
            </Typography>
          </Stack>

          <Typography
            variant="h4"
            sx={{
              fontWeight:
                800,
              lineHeight:
                1,
              fontVariantNumeric:
                'tabular-nums',
            }}
          >
            {
              props.value ===
                null
                ? 'Restricted'
                : props.value
                  .toLocaleString()
            }
          </Typography>

          {
            props.indicator
          }

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              minHeight:
                40,
            }}
          >
            {
              props.detail
            }
          </Typography>
        </Stack>
      </CardContent>
    </Card>
  )
}