// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:37cc; signature and types are provisional.
// Calls: [GDI::SETPIXEL, GDI::GETPIXEL, FUN_10a8_1cb4]
// Callers: [FUN_10a8_3854]

void __stdcall16far FUN_10a8_37cc(int param_1,int param_2)

{
  undefined2 unaff_CS;
  long lVar1;
  int local_c;
  uint local_a;
  int local_8;
  
  local_a = 0;
  local_8 = 0;
  do {
    local_c = 0;
    do {
      lVar1 = GETPIXEL(unaff_CS,local_a / 0x20,local_a % 0x20);
      if (lVar1 != -1) {
        SETPIXEL(0x2cf0,lVar1,local_a / 0x20 + param_1,param_2 + local_a % 0x20);
      }
      unaff_CS = 0x2cf0;
      local_a = local_a + 0xe5 & 0x3ff;
      local_c = local_c + 1;
    } while (local_c < 0x40);
    FUN_10a8_1cb4(1);
    local_8 = local_8 + 1;
  } while (local_8 < 0x10);
  return;
}


