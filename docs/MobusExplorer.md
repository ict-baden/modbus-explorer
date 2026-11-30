
# Modbus Explorer

## Linux Serial Port Access
You have to add your user to the **tty** group.
```
sudo usermod -a -G tty yourname
```

## Data Types

(defined by SMA)
S16
S32
S64
STR32
U16
U32
U64

(defined by SunSpec)
acc32
acc64
bitfield16
bitfield32
enum16
int16
int32
int64
str
/// SunSpec scale factor as signed integer (16bit)
/// Scale factors are used as exponents of a power of ten.
/// Negative scale factors push the decimal point to the left,
/// positive scale factors to the right
sunssf
uint16
uint32
uint64

(general)
FLOAT,
DOUBLE


## Data Formats

(defined by SMA)

ENUM
TAGLIST
FIX0
FIX1   // one decimal place
FIX2   // two decimal places
FIX3   // three decimal places
FIX4   // four decimal places
FUNKTION_SEC
FW
HW
IP4
RAW
REV
TEMP
TM
UTF8
DT
FLOAT
DOUBLE
FLAGS
