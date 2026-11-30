
# Modbus Device Detectors

The explorer is able to scan the network for devices which respond to modbus requests (port 502).

Unfortunately there is no specification to detect the type of the device.

## How it Works
The idea here is to supply detectors as executable files which will find out the device type by only supporting the network address.
The detector has to output a device record (JSON) to the console. 

Therefore the usage will be starting each detector supplied 
until one detects the device or no more detectors available, leaving the device unspecified.

**Example**

    ModbusDetectorWago 192.168.1.123
```json
    {
      "detected": true,
      "manufacturer": "WAGO",
      "modelNumber": "750-841"
    }
```
If the device detection was successful,
the detector should fill as many fields as possible.


## Device Profiles

The detector may provide a file name of a device profile (JSON).
This contains the specification of the supported modbus registers,
their use, datatype and optionally unit and comment. 

Using this profile the Modbus Explorer can display device data in a useful manner.