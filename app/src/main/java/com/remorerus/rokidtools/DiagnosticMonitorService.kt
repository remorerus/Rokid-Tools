package com.remorerus.rokidtools

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.os.Build
import android.os.Handler
import android.os.IBinder
import android.os.Looper
import android.os.SystemClock
import android.provider.Settings
import org.json.JSONObject
import java.io.File
import java.io.FileWriter
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

/**
 * User-started, low-impact diagnostic monitor.
 * Writes JSONL snapshots to app-specific external storage for later ADB pull.
 * It does not execute remote commands and does not change device settings.
 */
class DiagnosticMonitorService : Service() {
    companion object {
        const val ACTION_STOP = "com.remorerus.rokidtools.action.STOP_MONITOR"
        private const val CHANNEL_ID = "rokid_diagnostic_monitor"
        private const val NOTIFICATION_ID = 4101
        private const val INTERVAL_MS = 60_000L
    }

    private val handler = Handler(Looper.getMainLooper())
    private var outputFile: File? = null
    private val stamp = SimpleDateFormat("yyyyMMdd", Locale.US)

    private val sampleTask = object : Runnable {
        override fun run() {
            try {
                appendSnapshot()
            } catch (_: Exception) {
                // A failed sample must not crash the foreground service.
            }
            handler.postDelayed(this, INTERVAL_MS)
        }
    }

    override fun onCreate() {
        super.onCreate()
        createNotificationChannel()
        outputFile = createOutputFile()
        startForeground(NOTIFICATION_ID, buildNotification())
        appendEvent("monitor_started")
        handler.post(sampleTask)
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        if (intent?.action == ACTION_STOP) {
            appendEvent("monitor_stopped_by_user")
            handler.removeCallbacks(sampleTask)
            stopForeground(STOP_FOREGROUND_REMOVE)
            stopSelf()
            return START_NOT_STICKY
        }
        return START_STICKY
    }

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onDestroy() {
        handler.removeCallbacks(sampleTask)
        super.onDestroy()
    }

    private fun createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            val channel = NotificationChannel(
                CHANNEL_ID,
                "Rokid Tools — фоновая диагностика",
                NotificationManager.IMPORTANCE_LOW
            ).apply {
                description = "Периодическая запись диагностического состояния Rokid"
                setShowBadge(false)
            }
            getSystemService(NotificationManager::class.java).createNotificationChannel(channel)
        }
    }

    private fun buildNotification(): Notification {
        val openIntent = PendingIntent.getActivity(
            this, 0, Intent(this, MainActivity::class.java),
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )
        val stopIntent = PendingIntent.getService(
            this, 1, Intent(this, DiagnosticMonitorService::class.java).setAction(ACTION_STOP),
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )
        val builder = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            Notification.Builder(this, CHANNEL_ID)
        } else {
            @Suppress("DEPRECATION")
            Notification.Builder(this)
        }
        return builder
            .setSmallIcon(android.R.drawable.ic_menu_info_details)
            .setContentTitle("Rokid Tools: диагностика активна")
            .setContentText("Снимки состояния записываются раз в минуту")
            .setContentIntent(openIntent)
            .setOngoing(true)
            .addAction(android.R.drawable.ic_media_pause, "Остановить", stopIntent)
            .build()
    }

    private fun createOutputFile(): File? {
        val dir = getExternalFilesDir("diagnostics") ?: return null
        if (!dir.exists()) dir.mkdirs()
        return File(dir, "rokid-monitor-${stamp.format(Date())}.jsonl")
    }

    private fun appendSnapshot() {
        val battery = registerReceiver(null, IntentFilter(Intent.ACTION_BATTERY_CHANGED))
        val level = battery?.getIntExtra("level", -1) ?: -1
        val scale = battery?.getIntExtra("scale", -1) ?: -1
        val batteryPercent = if (level >= 0 && scale > 0) (level * 100 / scale) else -1

        val row = JSONObject()
            .put("type", "snapshot")
            .put("time", System.currentTimeMillis())
            .put("elapsedRealtimeMs", SystemClock.elapsedRealtime())
            .put("manufacturer", Build.MANUFACTURER)
            .put("model", Build.MODEL)
            .put("androidRelease", Build.VERSION.RELEASE)
            .put("sdk", Build.VERSION.SDK_INT)
            .put("build", Build.DISPLAY)
            .put("fingerprint", Build.FINGERPRINT)
            .put("adbEnabled", readGlobal("adb_enabled"))
            .put("wifiSetting", readGlobal("wifi_on"))
            .put("accessibilityEnabled", readSecure(Settings.Secure.ACCESSIBILITY_ENABLED))
            .put("enabledAccessibilityServices", readSecure(Settings.Secure.ENABLED_ACCESSIBILITY_SERVICES))
            .put("batteryPercent", batteryPercent)
        appendLine(row)
    }

    private fun appendEvent(name: String) {
        appendLine(
            JSONObject()
                .put("type", "event")
                .put("event", name)
                .put("time", System.currentTimeMillis())
                .put("elapsedRealtimeMs", SystemClock.elapsedRealtime())
        )
    }

    private fun appendLine(value: JSONObject) {
        val file = outputFile ?: return
        FileWriter(file, true).use { writer ->
            writer.append(value.toString()).append('\n')
        }
    }

    private fun readGlobal(key: String): String =
        try { Settings.Global.getString(contentResolver, key) ?: "unavailable" }
        catch (_: Exception) { "unavailable" }

    private fun readSecure(key: String): String =
        try { Settings.Secure.getString(contentResolver, key) ?: "unavailable" }
        catch (_: Exception) { "unavailable" }
}
