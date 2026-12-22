/*
  Arduino UNO (COM6) + 兩塊 L298N + 四顆液體幫浦

  B1、B2：注水（只在啟動時運轉一次）
  A1、A2：排水（每打爆一個物件運轉一次）

  Unity 指令：
    PUMP_NEW_SESSION：開始新一輪
    PUMP_FILL       ：初始注水一次
    PUMP_SPEED_UP   ：抽水一次（沿用舊指令名稱，Unity 不用改；不會加速）
    PUMP_STOP       ：停止所有幫浦
    PUMP_RESET      ：停止並清除排隊次數

  僅供未穿戴的桌面測試。
*/

// ==============================
// 1. 腳位
// ==============================

// A1：排水
const byte A1_IN1 = 8;
const byte A1_IN2 = 9;
const byte A1_EN  = 10;

// B1：注水
const byte B1_IN3 = 7;
const byte B1_IN4 = 6;
const byte B1_EN  = 5;

// A2：排水
const byte A2_IN1 = 2;
const byte A2_IN2 = 4;
const byte A2_EN  = 3;

// B2：注水
const byte B2_IN3 = 12;
const byte B2_IN4 = 13;
const byte B2_EN  = 11;

// ==============================
// 2. 運轉設定
// ==============================

const byte PUMP_PWM = 200;               // 固定轉速

const unsigned long FILL_TIME  = 60000;  // 注水時間 70 秒
const unsigned long DRAIN_TIME = 5000;   // 每次抽水時間
const unsigned long PAUSE_TIME = 500;   // 兩次動作間的停頓
const unsigned long MANUAL_DRAIN_TIME = 20000; // 手動排水 20 秒

// ==============================
// 3. 狀態
// ==============================

enum PumpState {
  IDLE,
  FILLING,
  PAUSE_AFTER_FILL,
  WAITING_FOR_HIT,
  DRAINING,
  PAUSE_AFTER_DRAIN,
  MANUAL_DRAINING    // 手動排水狀態
};

PumpState currentState = IDLE;
unsigned long stateStartTime = 0;

bool systemStopped = false;
bool hasFilled = false;

byte pendingDrains = 0;   // 排隊中的抽水次數

String receivedCommand = "";
bool commandOverflow = false;

// ==============================
// 4. 幫浦控制
// ==============================

void startPump(byte in1, byte in2, byte en) {
  digitalWrite(in1, HIGH);
  digitalWrite(in2, LOW);
  analogWrite(en, PUMP_PWM);
}

void stopPump(byte in1, byte in2, byte en) {
  analogWrite(en, 0);
  digitalWrite(in1, LOW);
  digitalWrite(in2, LOW);
}

void startFilling() {
  startPump(B1_IN3, B1_IN4, B1_EN);
  startPump(B2_IN3, B2_IN4, B2_EN);
}

void startDraining() {
  startPump(A1_IN1, A1_IN2, A1_EN);
  startPump(A2_IN1, A2_IN2, A2_EN);
}

void stopAllPumps() {
  stopPump(A1_IN1, A1_IN2, A1_EN);
  stopPump(B1_IN3, B1_IN4, B1_EN);
  stopPump(A2_IN1, A2_IN2, A2_EN);
  stopPump(B2_IN3, B2_IN4, B2_EN);
}

// ==============================
// 5. 切換狀態
// ==============================

void changeState(PumpState newState) {
  stopAllPumps();
  currentState = newState;
  stateStartTime = millis();

  switch (currentState) {
    case IDLE:
      Serial.println("PUMP_IDLE");
      break;

    case MANUAL_DRAINING:
      startDraining();
      Serial.println("A1 + A2 ON - Manual Draining");
      break;

    case FILLING:
      startFilling();
      Serial.println("B1 + B2 ON - Filling");
      break;

    case PAUSE_AFTER_FILL:
      Serial.println("FILL_COMPLETED");
      break;

    case WAITING_FOR_HIT:
      Serial.println("WAITING_FOR_UNITY");
      break;

    case DRAINING:
      startDraining();
      Serial.println("A1 + A2 ON - Draining");
      break;

    case PAUSE_AFTER_DRAIN:
      Serial.println("DRAIN_CYCLE_COMPLETED");
      break;
  }
}

// ==============================
// 6. 物件破壞：抽水一次
// ==============================

void requestDrain() {
  if (currentState == MANUAL_DRAINING) {
    Serial.println("PUMP_BUSY");
    return;
  }
  if (!hasFilled) {
    Serial.println("PUMP_NOT_READY");
    return;
  }

  if (currentState == WAITING_FOR_HIT) {
    changeState(DRAINING);
  }
  else if (pendingDrains < 255) {
    pendingDrains++;          // 正在抽水，排隊
    Serial.println("DRAIN_QUEUED");
  }
}

// ==============================
// 7. 處理 Unity 指令
// ==============================

void handleCommand(String command) {
  command.trim();

  if (command == "PUMP_NEW_SESSION") {
    systemStopped = false;
    hasFilled = false;
    pendingDrains = 0;
    changeState(IDLE);
    Serial.println("PUMP_SESSION_READY");
    return;
  }

  if (command == "PING") {
    if (!systemStopped && currentState == IDLE && !hasFilled) {
      Serial.println("PUMP_READY");
    } else {
      Serial.println("PUMP_NOT_READY");
    }
    return;
  }

  Serial.print("[Unity Command] ");
  Serial.println(command);

  if (command == "PUMP_STOP" || command == "PUMP_RESET") {
    systemStopped = true;
    pendingDrains = 0;
    changeState(IDLE);
    Serial.println(command == "PUMP_STOP" ? "PUMP_STOPPED" : "PUMP_RESET");
    return;
  }

  if (systemStopped) {
    Serial.println("PUMP_LOCKED");
    return;
  }
  // 手動排水測試
  if (command == "PUMP_DRAIN") {
    if (currentState == IDLE ||
        currentState == WAITING_FOR_HIT) {

      changeState(MANUAL_DRAINING);

    } else {
      Serial.println("PUMP_BUSY");
    }
    return;
  }

  if (command == "PUMP_FILL") {
    if (currentState != IDLE || hasFilled) {
      Serial.println("FILL_NOT_ALLOWED");
      return;
    }
    changeState(FILLING);
    return;
  }

  if (command == "PUMP_SPEED_UP") {
    requestDrain();
    return;
  }

  Serial.println("Unknown Command");
}

// ==============================
// 8. 接收 Serial
// ==============================

void receiveUnityCommand() {
  while (Serial.available() > 0) {
    char c = Serial.read();

    if (c == '\n') {
      if (!commandOverflow && receivedCommand.length() > 0) {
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
// 9. 非阻塞式狀態更新
// ==============================

void updatePumpState() {
  if (systemStopped) return;

  unsigned long elapsed = millis() - stateStartTime;

  switch (currentState) {
    case FILLING:
      if (elapsed >= FILL_TIME) changeState(PAUSE_AFTER_FILL);
      break;

    case PAUSE_AFTER_FILL:
      if (elapsed >= PAUSE_TIME) {
        hasFilled = true;
        changeState(WAITING_FOR_HIT);
      }
      break;

    case MANUAL_DRAINING:
      if (elapsed >= MANUAL_DRAIN_TIME) {
        changeState(hasFilled ? WAITING_FOR_HIT : IDLE);
        Serial.println("MANUAL_DRAIN_COMPLETED");
      }
      break;

    case DRAINING:
      if (elapsed >= DRAIN_TIME) changeState(PAUSE_AFTER_DRAIN);
      break;

    case PAUSE_AFTER_DRAIN:
      if (elapsed >= PAUSE_TIME) {
        if (pendingDrains > 0) {
          pendingDrains--;
          changeState(DRAINING);
        } else {
          changeState(WAITING_FOR_HIT);
        }
      }
      break;

    default:
      break;
  }
}

// ==============================
// 10. 初始化與主程式
// ==============================

void setup() {
  Serial.begin(9600);
  receivedCommand.reserve(64);

  const byte pins[] = {
    A1_IN1, A1_IN2, A1_EN, B1_IN3, B1_IN4, B1_EN,
    A2_IN1, A2_IN2, A2_EN, B2_IN3, B2_IN4, B2_EN
  };
  for (byte pin : pins) pinMode(pin, OUTPUT);

  stopAllPumps();
  Serial.println("PUMP_READY");
  changeState(IDLE);
  Serial.println("WAITING_FOR_PUMP_FILL");
}

void loop() {
  updatePumpState();
  receiveUnityCommand();
}