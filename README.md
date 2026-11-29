# Box Dragon

Box Dragon tracks a personal board game collection. It fills in game details from [BoardGameGeek](https://boardgamegeek.com), or you add games by hand. It runs on your own machine in Docker.

The repository, the images and the containers keep the name `bgci`, so the commands below use `bgci`.

## Quick start

You need [Docker Desktop](https://www.docker.com/products/docker-desktop/).

1. Download `docker-compose.yml` and `env.example` from the [latest release](https://github.com/dawidvanzyl/bgci/releases/latest). GitHub hides the leading dot on release files. Put both files in the same folder.
2. Copy the env file and fill it in:

   ```bash
   cp env.example .env
   ```

   Set `DB_PASSWORD` and `JOBS_DB_PASSWORD`. The stack does not start without them. The BGG values are optional.
3. Start the stack:

   ```bash
   docker compose up -d
   ```

4. Open `http://localhost:15000`.

For BGG search and sync, see [BGG setup](https://github.com/dawidvanzyl/bgci/wiki/BGG-setup).

## Documentation

The [wiki](https://github.com/dawidvanzyl/bgci/wiki) holds the full documentation:

- [Installation](https://github.com/dawidvanzyl/bgci/wiki/Installation)
- [Environment variables](https://github.com/dawidvanzyl/bgci/wiki/Environment-variables)
- [BGG setup](https://github.com/dawidvanzyl/bgci/wiki/BGG-setup)
- [Troubleshooting](https://github.com/dawidvanzyl/bgci/wiki/Troubleshooting)
- [Development](https://github.com/dawidvanzyl/bgci/wiki/Development)
- [Testing](https://github.com/dawidvanzyl/bgci/wiki/Testing)
- [Architecture](https://github.com/dawidvanzyl/bgci/wiki/Architecture)
