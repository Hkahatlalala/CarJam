// Google Apps Script for the CarJam playtest sheet.
// 1. Create a Google Sheet, then Extensions > Apps Script, paste this file, Save.
// 2. Deploy > New deployment > type "Web app": Execute as "Me", Who has access "Anyone". Deploy, allow access.
// 3. Copy the Web app URL (ends with /exec) into Assets/Game/Resources/CarJamPlaytestUrl.txt and rebuild the APK.
var COLUMNS = ["client_time", "player_id", "session_id", "app_version", "device", "level", "difficulty", "attempt",
  "result", "play_seconds", "time_limit", "time_left", "runs", "crashes", "rotations",
  "big_road_used", "show_line_used", "freeze_time_used"];

function doPost(e) {
  var lock = LockService.getScriptLock();
  lock.waitLock(10000);
  try {
    var sheet = SpreadsheetApp.getActiveSpreadsheet().getSheetByName("Data")
      || SpreadsheetApp.getActiveSpreadsheet().insertSheet("Data");
    if (sheet.getLastRow() === 0) sheet.appendRow(["server_time"].concat(COLUMNS));
    var p = e.parameter || {};
    var row = [new Date()];
    COLUMNS.forEach(function (c) { row.push(p[c] !== undefined ? p[c] : ""); });
    sheet.appendRow(row);
    return ContentService.createTextOutput("ok");
  } finally {
    lock.releaseLock();
  }
}

function doGet() { return ContentService.createTextOutput("CarJam playtest endpoint is running"); }
