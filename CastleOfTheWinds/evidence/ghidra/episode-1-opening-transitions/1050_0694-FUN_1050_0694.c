// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0694; signature and types are provisional.
// Calls: [FUN_10e0_0000, FUN_1050_26a6, FUN_1050_0a3a, FUN_10e8_0000, FUN_10d0_0000, FUN_10d8_0000, FUN_10c0_0000, FUN_10f0_0000, FUN_10c8_0000]
// Callers: [FUN_10b0_0ba6, FUN_1050_0494]

void __stdcall16far FUN_1050_0694(int param_1)

{
  switch(*(undefined2 *)(param_1 * 0x24 + 0x3d86)) {
  case 0:
    FUN_10c0_0000();
    goto LAB_1050_0705;
  case 1:
    FUN_10d0_0000();
    break;
  case 2:
    FUN_1050_0a3a();
    break;
  case 3:
    FUN_10d8_0000();
    break;
  case 4:
    FUN_10e0_0000();
    goto LAB_1050_0705;
  case 5:
    FUN_10e8_0000();
    break;
  case 6:
    FUN_10f0_0000();
    break;
  case 7:
    FUN_10c8_0000();
LAB_1050_0705:
    FUN_1050_26a6();
  }
  return;
}


