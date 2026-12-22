
#include <Servo.h>

Servo myservo;

// ==============================
// 1. 伺服馬達設定
// ==============================

const int SERVO_PIN = 9;

const int START_ANGLE = 0;
const int TARGET_ANGLE = 90;

const unsigned long HOLD_TIME = 1000;

// ==============================
// 2. 電磁鐵設定
// ==============================

const int MAGNET_PIN = 2;

// 低電位觸發繼電器
const int MAGNET_ON = LOW;
const int MAGNET_OFF = HIGH;

// 電磁鐵通電時間：1.5 秒
const unsigned long MAGNET_ON_TIME = 1500;

// 電磁鐵最短休息時間：10 秒
const unsigned long MAGNET_OFF_TIME = 10000;

// ==============================
// 3. 伺服馬達狀態
// ==============================

bool motorRunning = false;
unsigned long motorStartTime = 0;

// ==============================
// 4. 電磁鐵狀態
// ==============================

bool magnetRunning = false;
bool magnetCoolingDown = false;

unsigned long magnetStartTime = 0;
unsigned long magnetStopTime = 0;

// ==============================
// 5. Serial 接收設定
// ==============================

String receivedCommand = "";
bool commandOverflow = false;

// ==============================
// 6. 初始化
// ==============================

void setup() {

  // 確保電磁鐵預設關閉
  digitalWrite(MAGNET_PIN, MAGNET_OFF);
  pinMode(MAGNET_PIN, OUTPUT);

  Serial.begin(9600);

  receivedCommand.reserve(64);

  // 初始化伺服馬達
  myservo.attach(SERVO_PIN);
  myservo.write(START_ANGLE);

  Serial.println("ARDUINO_READY");
  Serial.println("SERVO_READY");
  Serial.println("MAGNET_READY");
}

// ==============================
// 7. 啟動伺服馬達
// ==============================

void startMotor() {

  if (motorRunning) {
    Serial.println("MOTOR_BUSY");
    return;
  }

  myservo.write(TARGET_ANGLE);

  motorStartTime = millis();
  motorRunning = true;

  Serial.println("MOTOR_START");
}

// ==============================
// 8. 更新伺服馬達狀態
// ==============================

void updateMotor() {

  if (motorRunning &&
      millis() - motorStartTime >= HOLD_TIME) {

    myservo.write(START_ANGLE);

    motorRunning = false;

    Serial.println("MOTOR_RETURN");
  }
}

// ==============================
// 9. 啟動電磁鐵
// ==============================

void startMagnet() {

  if (magnetRunning) {
    Serial.println("MAGNET_BUSY");
    return;
  }

  if (magnetCoolingDown) {
    Serial.println("MAGNET_COOLDOWN");
    return;
  }

  digitalWrite(MAGNET_PIN, MAGNET_ON);

  magnetStartTime = millis();
  magnetRunning = true;

  Serial.println("MAGNET_START");
}

// ==============================
// 10. 更新電磁鐵狀態
// ==============================

void updateMagnet() {

  // 通電達到設定時間後關閉
  if (magnetRunning &&
      millis() - magnetStartTime >= MAGNET_ON_TIME) {

    digitalWrite(MAGNET_PIN, MAGNET_OFF);

    magnetRunning = false;
    magnetCoolingDown = true;

    magnetStopTime = millis();

    Serial.println("MAGNET_STOP");
  }

  // 確認電磁鐵已完成休息
  if (magnetCoolingDown &&
      millis() - magnetStopTime >= MAGNET_OFF_TIME) {

    magnetCoolingDown = false;

    Serial.println("MAGNET_READY");
  }
}

// ==============================
// 11. 停止所有裝置
// ==============================

void stopAllDevices() {

  if (magnetRunning) {
    digitalWrite(MAGNET_PIN, MAGNET_OFF);

    magnetRunning = false;
    magnetCoolingDown = true;
    magnetStopTime = millis();
  }

  digitalWrite(MAGNET_PIN, MAGNET_OFF);

  myservo.write(START_ANGLE);
  motorRunning = false;

  Serial.println("ALL_DEVICES_STOPPED");
}

// ==============================
// 12. 處理 Unity 指令
// ==============================

void handleCommand(String command) {

  command.trim();

  Serial.print("[Unity Command] ");
  Serial.println(command);

  // 氣球伺服馬達
  if (command == "SOFA_COTTON") {

    startMotor();
    return;
  }

  // 電磁鐵觸發
  if (command == "MAGNET_HIT") {

    startMagnet();
    return;
  }

  // 停止所有裝置
  if (command == "STOP_ALL") {

    stopAllDevices();
    return;
  }

  // 測試通訊
  if (command == "PING") {

    Serial.println("ARDUINO_READY");
    return;
  }

  Serial.println("UNKNOWN_COMMAND");
}

// ==============================
// 13. 接收 Unity Serial 訊號
// ==============================

void receiveUnityCommand() {

  // 限制單次迴圈處理量
  byte processedBytes = 0;

  while (Serial.available() > 0 &&
         processedBytes < 32) {

    processedBytes++;

    char c = Serial.read();

    if (c == '\n') {

      if (!commandOverflow &&
          receivedCommand.length() > 0) {

        handleCommand(receivedCommand);
      }

      receivedCommand = "";
      commandOverflow = false;
    }

    else if (c != '\r') {

      if (receivedCommand.length() < 64) {

        receivedCommand += c;

      } else {

        commandOverflow = true;
      }
    }
  }
}

// ==============================
// 14. 主程式
// ==============================

void loop() {

  updateMotor();

  updateMagnet();

  receiveUnityCommand();
}
