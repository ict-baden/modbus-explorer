
Erzeuge aus der CSV Datei ein Modbus Profil gemäß folgender Spezifikation, 
Schlage im Internet die Beschreibung des im Dateinamen angegebenen Typs nach
und verwende auch diese Informationen.

Gib mir diese Spezifikation gemäß dem folgenden Format als YAML

{
  "Name": "Name des Gerätes",
  "ProductUrl": "URL bzw. Dateiname der Dokumentation",
  "OrderNumber": "Bestellnummer",
  "Version": "Version der Schnittstelle",
  "Units": [
    {
      "Id": 1,
      "Name": "Name des Units",
      // Liste der Werte
      "Items": [
        {
          "Group": "Gruppe der Werte",
          "Name": "Bezeichnung des Wertes",
          "Description": "Genauere Beschreibung der Bedeutung des Wertes",
          "Address": 0,          // Registeradresse
          "Function": 3,          // Modbus Funktion für den Zugriff
          "DataType": "U16",          // Datentyp
          "DataFormat": "FIX1",          // Datenformat
          "Access": "RO",          // Erlaubter Zugriff
          "Unit": "V"          // Optional Einheit des Wertes
        }m
        {
          "Group": "Information",
          "Name": "STATUS",
          "Description": "Genauere Beschreibung der Bedeutung des Wertes",
          "Address": 104,
          "Function": 3,
          "DataType": "U16",
          "DataFormat": "ENUM",
          "Access": "RO",
          "Values": [
              { "Available": 0 },
              { "Occupied": 1 },
              { "Reserved": 2 },
              { "Unavailable": 3 },
              { "Faulted": 4 },
              { "Preparing": 5 },
              { "Charging": 6 },
              { "Suspend": 7 },
              { "SuspendedEV": 8 },
              { "Finishing": 9 }
            ]
          }
    ]
    }
  ]
}

## Mögliche Werte für Function sind

// ** Bit access **
// Physical Discrete Inputs
ReadDiscreteInputs = 2,    

// Internal Bits Or Physical coils
ReadCoils = 1,
WriteSingleCoil = 5,
WriteMultipleCoils = 15,

Statt der Funktionen WriteSingleCoil und WriteMultipleCoils
soll die zugehörige Funktion ReadCoils verwendet werden.

// ** 16 bits access **
// Physical Input Registers
ReadInputRegisters = 4,

// Internal Registers Or Physical Output Registers
ReadHoldingRegisters = 3,
WriteSingleRegister = 6, 
WriteMultipleRegisters = 16,
ReadWriteMultipleRegisters = 23, 
MaskWriteMultipleRegisters = 22, 

Statt der Funktionen WriteSingleRegister und WriteMultipleRegisters
soll die zugehörige Funktion ReadHoldingRegisters verwendet werden.



## Mögliche Werte für ModbusDataAccess sind

RO = 0, // read only
WO = 1, // write only
RW = 2  // read and write

## Mögliche Datentypen sind
        
// SMA
S16 = 0,
S32 = 1,
S64 = 2,
/// 32-Byte-Datenfeld, im Format UTF8
STR32 = 3,
U16 = 4,
U32 = 5,
U64 = 6,

// SunSpec
acc32 = 7,
acc64 = 8,
bitfield16 = 9,
bitfield32 = 10,
enum16 = 11,
int16 = 12,
int32 = 13,
/// Store variable length string values in a fixed size register range using a NULL (0 value) to terminate or pad the string   
@string = 14,
/// SunSpec scale factor as signed integer (16bit)
/// Scale factors are used as exponents of a power of ten.
/// Negative scale factors push the decimal point to the left,
/// positive scale factors to the right
sunssf = 15,
uint16 = 16,
uint32 = 17,
uint64 = 18,

// general
FLOAT = 19,
DOUBLE = 20,

// SunSpec
int64 = 21,
ipaddr = 22,     // IPv4 address
ipv6addr = 23,   // IPv6 address

// general
bit = 24,        // i.e. coil

leU32 = 25,      // LOW-WORD first 32 bit value 
leU64 = 26,      // LOW-TO-HIGH 64 bit value 

EPOCH = 27,      // 32 bit unix timestamp
BCD32 = 28,      // big-endian packed BCD with left zero padding

eui48 = 29,       // SunSpec 48-bit MAC address
bitfield64 = 30,  // SunSpec   
pad = 31,         // SunSpec

EPOCH64 = 32      // 64 bit unix timestamp


## Mögliche Datenformate sind

ENUM = 0,   // one of a given list of values
TAGLIST = 1,    // use ENUM instead
FIX0 = 2,
FIX1 = 3,   // one decimal place
FIX2 = 4,   // two decimal places
FIX3 = 5,   // three decimal places
FIX4 = 6,   // four decimal places
FUNKTION_SEC = 7,
FW = 8,
HW = 9,
IP4 = 10,
IP6 = 11,
RAW = 12,
REV = 13,
TEMP = 14,
TM = 15,
UTF8 = 16,  // UTF-8 encoded characters
DT = 17,
FLOAT = 18,
DOUBLE = 19,
FLAGS = 20,     // bit coded flags
DATE_DE = 21,   // dd.mm.yyyy
TIME_DE = 22,   // hh:mm:ss
DATE_TIME = 23, // dd.mm.yyyy hh:mm:ss
SUNSSF = 24,    //  SunSpec scale factor (exponents of a power of ten)
PAD = 25
