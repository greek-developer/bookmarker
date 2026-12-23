# Tray icon and lifecycle

How a user starts, sees, opens and stops Bookmarker.

## No window, one icon

Bookmarker has no console window and no window of its own. Once the server is listening, an icon
appears in the notification area (Windows may keep it under the ^ arrow). It is the bookmark ribbon
of the page favicon, the same icon as the exe and at `GET /favicon.ico`. Its tooltip reads
`Bookmarker (<url>)`.

## The menu

Right-clicking the icon shows two items:

| Item | Does |
|---|---|
| Open UI | Opens the page in the default browser |
| Exit | Stops Bookmarker gracefully; the process ends with exit code 0 |

Double-clicking the icon does the same as Open UI. Ctrl+C no longer stops the app, because there is
no console: use Exit, or stop the task or the process.

## Which page it opens

The address the server actually bound, with the host `localhost`: a server bound to `*`, `[::]`, a
specific IP or `localhost` all open `http://localhost:<port>/`. A port change in the settings is
therefore followed by the icon. A server with no address (the in-memory test server) shows no icon.

## Starting

Bookmarker starts at every logon of the user who installed it, through a Task Scheduler task that
runs the exe directly in that user's interactive session. It is not a Windows Service: a service
runs in session 0, where a tray icon cannot be shown. The consequence is that Bookmarker runs only
while its user is logged on.

A second instance on the same port cannot start: it exits with code 1 and writes a `FATAL` entry to
the error log.

## Errors

The error log is `%LOCALAPPDATA%\Bookmarker\errors.log`. A line is a timestamp, a level (`ERROR` or
`FATAL`) and a message. It holds what a console would have shown:

- a failure that stops the app (a port in use, an invalid setting, an unhandled exception), as `FATAL`;
- a root config file that cannot be parsed;
- the default browser not being found when Open UI is used.

Once the file is over 1 MB it is moved to `errors.log.old`, replacing the previous one, and a new
file is started. Failing to write the log is ignored: logging never breaks a request. Bookmark
content and secrets are not written to it. A server with no address (the in-memory test server)
writes no file.

## Favicon

`GET /favicon.ico` returns the icon as `image/x-icon`, and every page links to it.
