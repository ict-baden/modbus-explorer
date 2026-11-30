using IctBaden.Modbus;

namespace ModbusExplorer.Test;

public class DeviceProfileTests
{
    private const string JsonProfile =
        """
        {
          "Name": "Test",
          "Version": "1.0",
          "Units": [
            {
              "Id": 1,
              "Name": "Unit",
              "Items": [
                {
                  "Name": "State",
                  "Address": 40001,
                  "Function": 3,
                  "DataType": "U16",
                  "DataFormat": "ENUM",
                  "Access": "RW",
                  "Values": [
                    { "Off": 0 },
                    { "On": 1 }
                  ]
                }
              ]
            }
          ]
        }
        """;

    private const string YamlProfile =
        """
        Name: Test
        Version: 1.0
        Units:
          - Id: 1
            Name: Unit
            Items:
              - Name: State
                Address: 40001
                Function: 3
                DataType: U16
                DataFormat: ENUM
                Access: RW
                Values:
                  Off: 0
                  On: 1
        """;

    [Fact]
    public void AllProfilesShouldBeLoadable()
    {
        var availableProfiles = DeviceProfileLoader.GetAvailableProfileNames();
        Assert.NotEmpty(availableProfiles);
        foreach (var profile in availableProfiles)
        {
            var deviceProfile = DeviceProfileLoader.Load(profile);
            Assert.True(string.IsNullOrEmpty(DeviceProfileLoader.LastError), $"Failed to load profile {profile}: {DeviceProfileLoader.LastError}");
            Assert.False(string.IsNullOrWhiteSpace(deviceProfile.Name), $"Profile {profile} has no name");
        }
    }

    [Theory]
    [InlineData(JsonProfile)]
    [InlineData(YamlProfile)]
    public void ProfileShouldBeParsedFromJsonAndYaml(string content)
    {
        var profile = DeviceProfileLoader.Parse(content);

        Assert.Equal("Test", profile.Name);
        Assert.Equal("1.0", profile.Version);
        var unit = Assert.Single(profile.Units);
        Assert.Equal(1, unit.Id);
        var item = Assert.Single(unit.Items);
        Assert.Equal((ushort)40001, item.Address);
        Assert.Equal(3, item.Function);
        Assert.Equal(ModbusDataType.U16, item.DataType);
        Assert.Equal(ModbusDataFormat.ENUM, item.DataFormat);
        Assert.Equal(ModbusDataAccess.RW, item.Access);
        Assert.Equal(0, item.Values["Off"]);
        Assert.Equal(1, item.Values["On"]);
    }
}
