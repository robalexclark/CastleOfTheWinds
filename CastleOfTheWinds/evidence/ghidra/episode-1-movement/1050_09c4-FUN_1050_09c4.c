// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:09c4; signature and types are provisional.
// Calls: [FUN_1050_0494, FUN_1090_0000, FUN_1058_1dba]
// Callers: [FUN_1040_0000]

void __stdcall16far FUN_1050_09c4(undefined2 param_1,undefined2 param_2)

{
  undefined2 uVar1;
  char *pcVar2;
  undefined2 local_6;
  
  pcVar2 = (char *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce2);
  if ((*pcVar2 == '\x12') || (*pcVar2 == '\x13')) {
    if (*pcVar2 == '\x12') {
      uVar1 = 8;
    }
    else {
      uVar1 = 0x10;
    }
    local_6 = FUN_1058_1dba(1,0,uVar1);
    if (local_6 != 0) {
      FUN_1090_0000(local_6);
    }
  }
  FUN_1050_0494(local_6,param_1,param_2);
  return;
}


