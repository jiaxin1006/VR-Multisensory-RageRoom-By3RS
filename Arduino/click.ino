const int magnetPin = 2; // 繼電器 IN 腳接在 Arduino D2

const unsigned long ON_TIME  = 1500;  // 通電 1.5 秒
const unsigned long OFF_TIME = 10000; // 斷電 10 秒

void setup() {
  Serial.begin(9600);

  digitalWrite(magnetPin, HIGH);
  pinMode(magnetPin, OUTPUT);

  Serial.println("START");
}

void loop() {
  Serial.println("ON");
  digitalWrite(magnetPin, LOW);
  delay(ON_TIME);

  Serial.println("OFF");
  digitalWrite(magnetPin, HIGH);
  delay(OFF_TIME);
}