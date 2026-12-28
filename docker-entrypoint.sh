#!/bin/sh
set -e

SEED_DB="/app/seed/x402dev.db"
DATA_DB="${X402_DATA_DB:-/app/data/x402dev.db}"

# Only seed an empty data directory. An existing database is never overwritten,
# so updates keep all data stored in the persistent volume.
if [ ! -f "$DATA_DB" ] && [ -f "$SEED_DB" ]; then
    mkdir -p "$(dirname "$DATA_DB")"
    cp "$SEED_DB" "$DATA_DB"
    echo "Seeded $DATA_DB from $SEED_DB"
fi

exec "$@"
