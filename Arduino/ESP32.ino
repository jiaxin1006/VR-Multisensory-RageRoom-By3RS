
#include <WiFi.h>
#include <WiFiUdp.h>

// ==============================
// 1. Wi-Fi 設定
// ==============================

const char* ssid = "yc";
const char* password = "yche0407";

// ==============================
// 2. UDP 通訊設定
// ==============================

WiFiUDP udp;

const int UDP_PORT = 4210;

char packetBuffer[128];

// ==============================
// 3. GPIO 腳位設定
// ==============================

const int MIST_PIN = 19;
const int FAN_PIN = 18;

// 霧化器：高電位觸發
const int MIST_ON = HIGH;
const int MIST_OFF = LOW;

// 紅色 Relay：高電位觸發
const int FAN_ON = HIGH;
const int FAN_OFF = LOW;

// ==============================
// 4. 裝置運作時間
// ==============================

const unsigned long MIST_DURATION = 10000;
const unsigned long FAN_DURATION = 10000;

bool mistRunning = false;
bool fanRunning = false;

unsigned long mistStartTime = 0;
unsigned long fanStartTime = 0;

// ==============================
// 5. Wi-Fi 連線
// ==============================

void connectWiFi() {

  WiFi.mode(WIFI_STA);
  WiFi.begin(ssid, password);

  Serial.println("Connecting to WiFi...");

  while (WiFi.status() != WL_CONNECTED) {
    delay(500);
    Serial.print(".");
  }

  Serial.println();
  Serial.println("WiFi Connected!");

  Serial.print("IP Address: ");
  Serial.println(WiFi.localIP());

  // 啟動 UDP 接收
  udp.stop();

  if (udp.begin(UDP_PORT)) {
    Serial.print("UDP Port: ");
    Serial.println(UDP_PORT);
    Serial.println("System Ready");
  } else {
    Serial.println("UDP Start Failed");
  }
}

// ==============================
// 6. 霧化器控制
// ==============================

void startMist() {

  // 避免重複指令延長運作時間
  if (mistRunning) return;

  digitalWrite(MIST_PIN, MIST_ON);

  mistStartTime = millis();
  mistRunning = true;

  Serial.println("Mist ON");
}

void stopMist() {

  digitalWrite(MIST_PIN, MIST_OFF);

  mistRunning = false;

  Serial.println("Mist OFF");
}

// ==============================
// 7. 風扇控制
// ==============================

void startFan() {

  if (fanRunning) return;

  digitalWrite(FAN_PIN, FAN_ON);

  fanStartTime = millis();
  fanRunning = true;

  Serial.println("Fan ON");
}

void stopFan() {

  digitalWrite(FAN_PIN, FAN_OFF);

  fanRunning = false;

  Serial.println("Fan OFF");
}

// ==============================
// 8. 接收 Unity 指令
// ==============================

void receiveUnityCommand() {

  int packetSize = udp.parsePacket();

  if (packetSize > 0) {

    int len = udp.read(
      packetBuffer,
      sizeof(packetBuffer) - 1
    );

    if (len <= 0) return;

    packetBuffer[len] = '\0';

    String command = String(packetBuffer);
    command.trim();

    Serial.print("[Unity Command] ");
    Serial.println(command);

    // 花瓶破碎
    if (command == "VASE_MIST") {

      startMist();

    }

    // 門板破碎
    else if (command == "DOOR_WIND") {

      startFan();

    }

    // 緊急停止
    else if (command == "STOP_ALL") {

      stopMist();
      stopFan();

    }

    else {

      Serial.println("Unknown Command");

    }
  }
}

// ==============================
// 9. 檢查裝置運作時間
// ==============================

void updateDevices() {

  unsigned long currentTime = millis();

  if (mistRunning &&
      currentTime - mistStartTime >= MIST_DURATION) {

    stopMist();
  }

  if (fanRunning &&
      currentTime - fanStartTime >= FAN_DURATION) {

    stopFan();
  }
}

// ==============================
// 10. 初始化
// ==============================

void setup() {

  Serial.begin(115200);

  digitalWrite(MIST_PIN, MIST_OFF);
  digitalWrite(FAN_PIN, FAN_OFF);

  pinMode(MIST_PIN, OUTPUT);
  pinMode(FAN_PIN, OUTPUT);

  stopMist();
  stopFan();

  connectWiFi();
}

// ==============================
// 11. 主程式
// ==============================

void loop() {

  // Wi-Fi 斷線保護
  if (WiFi.status() != WL_CONNECTED) {

    stopMist();
    stopFan();

    Serial.println("WiFi Disconnected!");

    connectWiFi();
  }

  // 檢查是否收到 Unity 指令
  receiveUnityCommand();

  // 檢查裝置是否需要停止
  updateDevices();
}
