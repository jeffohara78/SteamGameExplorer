# Steam Game Explorer

Steam Game Explorer is a .NET 8 console application that lets users search, browse, inspect, compare, and save Steam games without needing a Steam account, username, or API key.

## Features

- Search games by title or keyword
- Browse special offers, top sellers, new releases, and coming-soon games
- Explore common game genres
- Inspect a game by Steam App ID
- View price, release date, developers, publishers, genres, platforms, description, and Metacritic score
- View current-player counts when available
- View recent game news
- View PC requirements and screenshot links
- Compare two games
- Save favorites in JSON
- Keep a recent-game history in JSON
- Cache API responses for ten minutes
- Handle timeouts, unavailable data, malformed responses, and HTTP errors

## Requirements

- Visual Studio 2022 or newer, or the .NET 8 SDK
- Internet access while using live Steam information

## Run

Open `SteamGameExplorer.sln` in Visual Studio and press Ctrl+F5.

Or run:

dotnet run --project SteamGameExplorer/SteamGameExplorer.csproj

The app creates `favorites.json` and `recent-games.json` inside its output Data folder.
