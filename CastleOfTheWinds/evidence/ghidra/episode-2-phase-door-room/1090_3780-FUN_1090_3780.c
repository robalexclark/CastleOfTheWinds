// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:3780; signature and types are provisional.
// Calls: [GDI::SETPIXEL, FUN_1090_1cb4, GDI::GETPIXEL]
// Callers: [FUN_1090_3808]

void __stdcall16far FUN_1090_3780(int param_1,int param_2)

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
        SETPIXEL(0x32f0,lVar1,local_a / 0x20 + param_1,local_a % 0x20 + param_2);
      }
      unaff_CS = 0x32f0;
      local_a = local_a + 0xe5 & 0x3ff;
      local_c = local_c + 1;
    } while (local_c < 0x40);
    FUN_1090_1cb4(1);
    local_8 = local_8 + 1;
  } while (local_8 < 0x10);
  return;
}


